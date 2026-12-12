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

        /// <summary>
        /// What a scan learned, and the source that answered it, so the records that moved are fetched from that same source.
        /// A scan has no source when the connector cannot sweep, or cannot sweep this connection yet.
        /// </summary>
        internal sealed record IdentityScan(IIncrementalSource? Source, bool Succeeded, List<RemoteRecordStamp> Stamps)
        {
            public bool TrackerCanBeScanned => Source is not null;

            public static IdentityScan NotScannable { get; } = new(Source: null, Succeeded: false, Stamps: []);
        }

        private IWorkTrackingConnector ConnectorFor(PortfolioOnItsConnection portfolio)
        {
            return workTrackingConnectorFactory.GetWorkTrackingConnector(portfolio.Connection.WorkTrackingSystem);
        }

        // Compared per item against the stored stamp. No global watermark, so clock skew and
        // server-time drift stay out of the design. A record nobody stored yet has always moved.
        internal static bool HasMoved<TStored>(RemoteRecordStamp record, List<TStored> storedRecords) where TStored : WorkItemBase
        {
            var stored = storedRecords.Find(candidate => candidate.ReferenceId == record.ReferenceId);

            return stored?.LastChangedRemote != record.ChangedAt;
        }

        private async Task<RemoteFeatureFetch> FetchEveryFeature(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio, CancellationToken stopping)
        {
            var recordsFromTracker = (await FeatureSourceFor(connector, portfolio).GetFeaturesForPortfolio(portfolio, stopping)).ToList();
            var actualFeatures = refreshFindings.DeduplicateByReferenceId(recordsFromTracker, portfolio.Portfolio.Name, feature => feature.ReferenceId);

            return new RemoteFeatureFetch(
                actualFeatures,
                actualFeatures.ConvertAll(feature => feature.ReferenceId),
                SyncOutcome.FullSync(recordsFromTracker.Count));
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
                : await FetchEveryFeature(connector, portfolio, Stopping);

            var placements = parentPlacement.PlaceWhatTheLinksLeftOpen(portfolio, ParentPlacementReport.Portfolio(portfolio.Portfolio.Name), ParentNarrowing.DoNotNarrow, fetch.Features);
            var findings = refreshFindings.ReportWhatTheSettingsLeftUnread($"Portfolio {portfolio.Portfolio.Name}", fetch.Outcome, fetch.Features, setting => RefreshFindingsReporter.TheSettingIsRead(portfolio.Portfolio, setting));

            return fetch with { Outcome = ParentPlacementPolicy.CountingThePlacements(fetch.Outcome, placements) with { Findings = findings } };
        }

        /// <summary>The scan for the portfolio: the same Feature query, asking only for identity plus the remote change stamp.</summary>
        private async Task<IdentityScan> ScanRemoteFeatureIdentities(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio)
        {
            if (connector is not IIncrementalSource source || !source.SupportsIncrementalSync(portfolio.Connection))
            {
                return IdentityScan.NotScannable;
            }

            try
            {
                return new IdentityScan(source, Succeeded: true, Stamps: [.. await source.SweepFeaturesForPortfolio(portfolio, Stopping)]);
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

                return new IdentityScan(source, Succeeded: false, Stamps: []);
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
                .FindAll(record => HasMoved(record, storedFeatures))
                .ConvertAll(record => record.ReferenceId);

            List<Feature> downloaded = movedReferenceIds.Count == 0
                ? []
                : refreshFindings.DeduplicateByReferenceId((await source.GetFeaturesForPortfolio(portfolio, movedReferenceIds, Stopping)).ToList(), portfolio.Portfolio.Name, feature => feature.ReferenceId);

            return new RemoteFeatureFetch(
                downloaded,
                sweptOnce.ConvertAll(record => record.ReferenceId),
                SyncOutcome.DeltaSync(sweptOnce.Count, downloaded.Count));
        }

        /// <summary>
        /// The same decision for the parent Features, over the keys the portfolio STORES. The download is the
        /// existing keyed <c>GetParentFeaturesDetails</c> asked for a shorter key list, and the mode goes
        /// through the same resolver - over the stored PARENTS, which are not members of
        /// <c>portfolio.Features</c> and so are resolved from storage by reference id. A parent whose links
        /// name several issues is placed among them the way a Portfolio's Features are, and named on a line
        /// of its own, but the parent sweep stays out of <see cref="SyncOutcome"/>: the Portfolio's row
        /// counts the Portfolio's own Features. A parent the tracker sends twice is placed and stored once.
        /// The fetch shape is the PORTFOLIO's own answer, passed down rather than compared a second time.
        /// </summary>
        public async Task<List<Feature>> ResolveRemoteParentFeatureFetch(PortfolioOnItsConnection portfolio, List<string> parentFeatureIds, List<Feature> storedParentFeatures, bool fetchShapeChanged)
        {
            var connector = ConnectorFor(portfolio);
            var scan = await ScanRemoteParentFeatureIdentities(connector, portfolio, parentFeatureIds);

            var mode = SyncModeResolver.Resolve(
                scan.TrackerCanBeScanned,
                storedParentFeatures,
                scan.Succeeded,
                fetchShapeChanged);

            var parentFeatures = mode == SyncMode.Delta
                ? await FetchOnlyTheParentFeaturesThatMoved(connector, portfolio, parentFeatureIds, storedParentFeatures, scan.Stamps)
                : refreshFindings.DeduplicateByReferenceId(await FeatureSourceFor(connector, portfolio).GetParentFeaturesDetails(portfolio, parentFeatureIds, Stopping), portfolio.Portfolio.Name, feature => feature.ReferenceId);

            _ = parentPlacement.PlaceWhatTheLinksLeftOpen(portfolio, ParentPlacementReport.ParentsOfThePortfoliosFeatures(portfolio.Portfolio.Name), ParentNarrowing.DoNotNarrow, parentFeatures);

            return parentFeatures;
        }

        /// <summary>The scan for the parent half: the same keyed query, asking only for identity plus the remote change stamp.</summary>
        private async Task<IdentityScan> ScanRemoteParentFeatureIdentities(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio, List<string> parentFeatureIds)
        {
            if (connector is not IIncrementalSource source || !source.SupportsIncrementalSync(portfolio.Connection))
            {
                return IdentityScan.NotScannable;
            }

            try
            {
                return new IdentityScan(source, Succeeded: true, Stamps: [.. await source.SweepParentFeatures(portfolio, parentFeatureIds, Stopping)]);
            }
            // Same rule again: a half-scanned key list falls back to downloading every parent, and says so.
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
                    "Parent Feature identity scan failed for Portfolio {PortfolioName} - downloading every parent instead.",
                    portfolio.Portfolio.Name);

                return new IdentityScan(source, Succeeded: false, Stamps: []);
            }
        }

        /// <summary>
        /// The download half for parent Features, over the keys the portfolio stores. A cycle in which no
        /// parent moved asks for nothing at all - a keyed query for an empty key set is still a remote
        /// round trip.
        /// </summary>
        private async Task<List<Feature>> FetchOnlyTheParentFeaturesThatMoved(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio, List<string> parentFeatureIds, List<Feature> storedParentFeatures, List<RemoteRecordStamp> sweptRecords)
        {
            var sweptOnce = refreshFindings.DeduplicateByReferenceId(sweptRecords, portfolio.Portfolio.Name, record => record.ReferenceId);

            var keysToDownload = parentFeatureIds.FindAll(
                parentFeatureId => TheSweepDidNotVouchForThisParent(parentFeatureId, sweptOnce, storedParentFeatures));

            return keysToDownload.Count == 0
                ? []
                : refreshFindings.DeduplicateByReferenceId(await FeatureSourceFor(connector, portfolio).GetParentFeaturesDetails(portfolio, keysToDownload, Stopping), portfolio.Portfolio.Name, feature => feature.ReferenceId);
        }

        // A parent stays stored for as long as a Feature in a portfolio names it, whatever the sweep
        // reported, so a stored key the sweep did not answer for is DOWNLOADED, never read as departed.
        private static bool TheSweepDidNotVouchForThisParent(string parentFeatureId, List<RemoteRecordStamp> sweptOnce, List<Feature> storedParentFeatures)
        {
            var swept = sweptOnce.Find(record => record.ReferenceId == parentFeatureId);

            return swept == null || HasMoved(swept, storedParentFeatures);
        }

        // A tracker with no records a Portfolio could roll up over fails the refresh here, before anything is written.
        private static IFeatureSource FeatureSourceFor(IWorkTrackingConnector connector, PortfolioOnItsConnection portfolio)
        {
            return connector as IFeatureSource
                ?? throw new NotSupportedException($"Reading Features is not supported for {portfolio.Connection.WorkTrackingSystem}.");
        }
    }
}
