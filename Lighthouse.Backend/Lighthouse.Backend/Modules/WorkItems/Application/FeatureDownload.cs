using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.UpdateQueue;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class FeatureDownload(
        ILogger<FeatureDownload> logger,
        UpdateCancellationContext cancellationContext,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        ParentPlacementPolicy parentPlacement,
        RefreshFindingsReporter refreshFindings)
    {
        /// <summary>
        /// Whether the refresh this call belongs to has been told to stop. Read from the ambient context the
        /// update queue sets and handed to the connector explicitly: the pipeline is where the ambient
        /// belongs, and a driven adapter should be told rather than have to go looking.
        /// </summary>
        private CancellationToken Stopping => cancellationContext.Current;

        /// <summary>
        /// What one portfolio refresh has to work with: the Feature payloads it downloaded, every reference
        /// id the query still returns, and what to report to the operator. The second is the one the
        /// portfolio's membership is rebuilt from - never the first. Ordered rather than a set, because
        /// Features tied on their order value fall back to arrival order until the save gives them an id.
        /// </summary>
        public sealed record RemoteFeatureFetch(List<Feature> Features, List<string> StillOnTheTracker, SyncOutcome Outcome);

        private IWorkTrackingConnector ConnectorFor(PortfolioOnItsConnection portfolio)
        {
            return workTrackingConnectorFactory.GetWorkTrackingConnector(portfolio.Connection.WorkTrackingSystem);
        }

        private async Task<RemoteFeatureFetch> FetchEveryFeature(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio, List<Feature> storedFeatures, CancellationToken stopping)
        {
            if (connector is IUnreadableItemSource source)
            {
                return await FetchWhatCanBeRead(source, portfolio, storedFeatures, stopping);
            }

            var recordsFromTracker = (await FeatureSourceFor(connector, portfolio).GetFeaturesForPortfolio(portfolio, stopping)).ToList();
            var actualFeatures = refreshFindings.DeduplicateByReferenceId(recordsFromTracker, portfolio.Portfolio.Name, feature => feature.ReferenceId);

            return new RemoteFeatureFetch(
                actualFeatures,
                actualFeatures.ConvertAll(feature => feature.ReferenceId),
                SyncOutcome.FullSync(recordsFromTracker.Count));
        }

        /// <summary>The source itself says which stored items stay, because only it can tell a missing item from an unreadable one.</summary>
        private async Task<RemoteFeatureFetch> FetchWhatCanBeRead(IUnreadableItemSource source, PortfolioOnItsConnection upperUnit, List<Feature> storedItems, CancellationToken stopping)
        {
            var read = await source.ReadUpperItems(upperUnit, storedItems.ConvertAll(item => item.ReferenceId), stopping);

            refreshFindings.ReportWhatCouldNotBeRead(upperUnit.Portfolio.Name, read.Unreadable, read.InDoubt);

            return new RemoteFeatureFetch([.. read.Items], [.. read.Kept], SyncOutcome.FullSync(read.Items.Count));
        }

        /// <summary>
        /// Whether to download every Feature of the portfolio or only those that moved. It mirrors the
        /// Team's Work Item download deliberately rather than sharing it: a Feature is not a Work Item, so
        /// the two download different records into different shapes. It scans unconditionally for the same
        /// reason the team path does: a scan that fails or is refused downloads every Feature.
        /// </summary>
        public async Task<RemoteFeatureFetch> ResolveRemoteFeatureFetch(PortfolioOnItsConnection portfolio, List<Feature> storedFeatures, bool fetchShapeChanged)
        {
            var connector = ConnectorFor(portfolio);
            var scan = await ScanRemoteFeatureIdentities(connector, portfolio);

            var mode = SyncModeResolver.Resolve(
                scan.TrackerCanBeScanned,
                storedFeatures,
                scan.Succeeded,
                fetchShapeChanged);

            var fetch = mode == SyncMode.Delta && scan.Source is { } source
                ? await FetchOnlyTheFeaturesThatMoved(source, portfolio, storedFeatures, scan.Stamps)
                : await FetchEveryFeature(connector, portfolio, storedFeatures, Stopping);

            var placements = parentPlacement.PlaceWhatTheLinksLeftOpen(portfolio, ParentPlacementReport.Portfolio(portfolio.Portfolio.Name), ParentNarrowing.DoNotNarrow, fetch.Features);
            var findings = refreshFindings.ReportWhatTheSettingsLeftUnread($"Portfolio {portfolio.Portfolio.Name}", fetch.Outcome, fetch.Features, setting => RefreshFindingsReporter.TheSettingIsRead(portfolio.Portfolio, setting));

            return fetch with { Outcome = ParentPlacementPolicy.CountingThePlacements(fetch.Outcome, placements) with { Findings = findings } };
        }

        /// <summary>The scan for the portfolio: the same Feature query, asking only for identity plus the remote change stamp.</summary>
        private async Task<IncrementalSync.IdentityScan> ScanRemoteFeatureIdentities(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio)
        {
            if (connector is not IIncrementalSource source || !source.SupportsIncrementalSync(portfolio.Connection))
            {
                return IncrementalSync.IdentityScan.NotScannable;
            }

            try
            {
                return new IncrementalSync.IdentityScan(source, Succeeded: true, Stamps: [.. await source.SweepFeaturesForPortfolio(portfolio, Stopping)]);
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
                // The sink renders the exception itself, so interpolating its message into the template as
                // well would print the failure text twice on the operator's one line.
                logger.LogWarning(
                    exception,
                    "Identity scan failed for Portfolio {PortfolioName} - downloading the whole query instead.",
                    portfolio.Portfolio.Name);

                return new IncrementalSync.IdentityScan(source, Succeeded: false, Stamps: []);
            }
        }

        /// <summary>
        /// The download for the portfolio: full Feature payloads for the records whose stamp moved, and
        /// for nothing else. A cycle in which nothing moved asks for nothing - a keyed query for an empty
        /// key set is still a remote round trip.
        /// </summary>
        private async Task<RemoteFeatureFetch> FetchOnlyTheFeaturesThatMoved(IIncrementalSource source, PortfolioOnItsConnection portfolio, List<Feature> storedFeatures, List<RemoteRecordStamp> sweptRecords)
        {
            var sweptOnce = refreshFindings.DeduplicateByReferenceId(sweptRecords, portfolio.Portfolio.Name, record => record.ReferenceId);
            var movedReferenceIds = sweptOnce
                .FindAll(record => IncrementalSync.HasMoved(record, storedFeatures))
                .ConvertAll(record => record.ReferenceId);

            List<Feature> downloaded = movedReferenceIds.Count == 0
                ? []
                : refreshFindings.DeduplicateByReferenceId((await source.GetFeaturesForPortfolio(portfolio, movedReferenceIds, Stopping)).ToList(), portfolio.Portfolio.Name, feature => feature.ReferenceId);

            return new RemoteFeatureFetch(
                downloaded,
                sweptOnce.ConvertAll(record => record.ReferenceId),
                SyncOutcome.DeltaSync(sweptOnce.Count, downloaded.Count));
        }

        // A tracker with no records a Portfolio could roll up over fails the refresh here, before anything is written.
        private static IFeatureSource FeatureSourceFor(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio)
        {
            return connector as IFeatureSource
                ?? throw new NotSupportedException($"Reading Features is not supported for {portfolio.Connection.WorkTrackingSystem}.");
        }
    }
}
