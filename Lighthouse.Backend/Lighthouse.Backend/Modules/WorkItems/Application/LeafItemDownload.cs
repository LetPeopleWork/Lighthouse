using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.UpdateQueue;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class LeafItemDownload(
        ILogger<LeafItemDownload> logger,
        UpdateCancellationContext cancellationContext,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        ParentPlacementPolicy parentPlacement,
        RefreshFindingsReporter refreshFindings)
    {
        private const int MostNamedInOneLogLine = 20;

        /// <summary>
        /// Whether the refresh this call belongs to has been told to stop. Read from the ambient context the
        /// update queue sets and handed to the connector explicitly: the pipeline is where the ambient
        /// belongs, and a driven adapter should be told rather than have to go looking.
        /// </summary>
        private CancellationToken Stopping => cancellationContext.Current;

        public IWorkTrackingConnector ConnectorFor(TeamOnItsConnection team)
            => workTrackingConnectorFactory.GetWorkTrackingConnector(team.Connection.WorkTrackingSystem);

        /// <summary>
        /// How much this cycle downloads, and the download itself. Every refresh scans first, because the
        /// scan is what lets it skip the records that did not move. That is safe to do unconditionally: a
        /// connector that cannot enumerate its query reliably says so before any request is sent, and a scan
        /// that fails or is refused downloads the whole query, exactly as if no scan had been tried.
        /// </summary>
        public async Task<RemoteFetch> ResolveRemoteFetch(IWorkTrackingConnector connector, TeamOnItsConnection team, List<WorkItem> storedWorkItems, bool fetchShapeChanged)
        {
            var scan = await ScanRemoteIdentities(connector, team);

            var mode = SyncModeResolver.Resolve(
                scan.TrackerCanBeScanned,
                storedWorkItems,
                scan.Succeeded,
                fetchShapeChanged);

            var fetch = mode == SyncMode.Delta && scan.Source is { } source
                ? await FetchOnlyWhatMoved(source, team, storedWorkItems, scan.Stamps)
                : await FetchEverything(connector, team, storedWorkItems);

            var placements = parentPlacement.PlaceWhatTheLinksLeftOpen(team, ParentPlacementReport.Team(team.Team.Name), ParentNarrowing.Narrow, fetch.WorkItems);
            var findings = refreshFindings.ReportWhatTheSettingsLeftUnread($"Team {team.Team.Name}", fetch.Outcome, fetch.WorkItems, _ => true);

            return fetch with { Outcome = ParentPlacementPolicy.CountingThePlacements(fetch.Outcome, placements) with { Findings = findings } };
        }

        /// <summary>
        /// What one refresh has to work with: the payloads it downloaded, every reference id the query
        /// still returns - removal is a set difference against the whole query, never against what was
        /// downloaded - and what to report to the operator.
        /// </summary>
        public sealed record RemoteFetch(List<WorkItem> WorkItems, HashSet<string> StillOnTheTracker, SyncOutcome Outcome);

        /// <summary>The scan: the same query, asking only for identity plus the remote change stamp.</summary>
        private async Task<IncrementalSync.IdentityScan> ScanRemoteIdentities(IWorkTrackingConnector connector, TeamOnItsConnection team)
        {
            if (connector is not IIncrementalSource source || !source.SupportsIncrementalSync(team.Connection))
            {
                return IncrementalSync.IdentityScan.NotScannable;
            }

            try
            {
                return new IncrementalSync.IdentityScan(source, Succeeded: true, Stamps: [.. await source.SweepWorkItemsForTeam(team, Stopping)]);
            }
            // A half-scanned query is the one answer never allowed, so any scan failure falls back to the
            // whole query - loudly, or nobody learns the cheap path stopped working.
            // A cancel is not a tracker failure. Caught below it is logged as a scan that broke, and the
            // refresh is then escalated to a full download - spending the rate limit the operator cancelled
            // to protect, and telling them the cheap path stopped working when in fact they stopped it.
            catch (OperationCanceledException)
            {
                throw;
            }
#pragma warning disable CA1031
            catch (Exception exception)
#pragma warning restore CA1031
            {
                // The sink renders the exception as ':: <Type>: <Message>', so interpolating exception.Message
                // into the template as well would print the failure text twice on the operator's one line.
                logger.LogWarning(
                    exception,
                    "Identity scan failed for Team {TeamName} - downloading the whole query instead.",
                    team.Team.Name);

                return new IncrementalSync.IdentityScan(source, Succeeded: false, Stamps: []);
            }
        }

        private async Task<RemoteFetch> FetchEverything(IWorkTrackingConnector connector, TeamOnItsConnection team, List<WorkItem> storedWorkItems)
        {
            if (connector is IUnreadableItemSource source)
            {
                return await FetchWhatCanBeRead(source, team, storedWorkItems);
            }

            var recordsFromTracker = (await connector.GetWorkItemsForTeam(team, Stopping)).ToList();
            var actualWorkItems = refreshFindings.DeduplicateByReferenceId(recordsFromTracker, team.Team.Name, workItem => workItem.ReferenceId);

            return new RemoteFetch(
                actualWorkItems,
                [.. actualWorkItems.Select(workItem => workItem.ReferenceId)],
                SyncOutcome.FullSync(recordsFromTracker.Count));
        }

        /// <summary>The source itself says which stored items stay, because only it can tell a missing item from an unreadable one.</summary>
        private async Task<RemoteFetch> FetchWhatCanBeRead(IUnreadableItemSource source, TeamOnItsConnection team, List<WorkItem> storedWorkItems)
        {
            var read = await source.ReadLeafItems(team, storedWorkItems.ConvertAll(item => item.ReferenceId), Stopping);

            if (read.Unreadable.Count > 0)
            {
                logger.LogWarning(
                    "{UnitName}: {UnreadableCount} items cannot be read, so what is stored of them stays as it is: {UnreadableItems}",
                    team.Team.Name,
                    read.Unreadable.Count,
                    Named([.. read.Unreadable.Select(item => $"{item.Name} ({item.Reason})")]));
            }

            if (read.InDoubt.Count > 0)
            {
                logger.LogWarning(
                    "{UnitName}: no item is removed, because the ID in {DoubtfulCount} files could be wrong: {DoubtfulFiles}",
                    team.Team.Name,
                    read.InDoubt.Count,
                    Named(read.InDoubt));
            }

            return new RemoteFetch([.. read.Items], [.. read.Kept], SyncOutcome.FullSync(read.Items.Count));
        }

        private static string Named(IReadOnlyList<string> names)
        {
            var shown = string.Join(", ", names.Take(MostNamedInOneLogLine));
            return names.Count > MostNamedInOneLogLine ? $"{shown} and {names.Count - MostNamedInOneLogLine} more" : shown;
        }

        /// <summary>The download: full payloads for the records whose stamp moved, and for nothing else.</summary>
        private async Task<RemoteFetch> FetchOnlyWhatMoved(IIncrementalSource source, TeamOnItsConnection team, List<WorkItem> storedWorkItems, List<RemoteRecordStamp> sweptRecords)
        {
            var sweptOnce = refreshFindings.DeduplicateByReferenceId(sweptRecords, team.Team.Name, record => record.ReferenceId);
            var movedReferenceIds = sweptOnce
                .FindAll(record => IncrementalSync.HasMoved(record, storedWorkItems))
                .ConvertAll(record => record.ReferenceId);

            List<WorkItem> downloaded = movedReferenceIds.Count == 0
                ? []
                : refreshFindings.DeduplicateByReferenceId((await source.GetWorkItemsForTeam(team, movedReferenceIds, Stopping)).ToList(), team.Team.Name, workItem => workItem.ReferenceId);

            return new RemoteFetch(
                downloaded,
                [.. sweptOnce.Select(record => record.ReferenceId)],
                SyncOutcome.DeltaSync(sweptRecords.Count, downloaded.Count));
        }
    }
}
