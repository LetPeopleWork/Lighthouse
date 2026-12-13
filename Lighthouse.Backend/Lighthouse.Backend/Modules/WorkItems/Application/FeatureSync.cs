using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class FeatureSync(
        IFeatureRepository featureRepository,
        IFeatureOrdering featureOrdering,
        FeatureDownload featureDownload,
        FeatureTransitionWriter featureTransitionWriter,
        FeatureBlockedEvents featureBlockedEvents,
        StoredFeatureUpdate storedFeatureUpdate,
        IItemHolders itemHolders)
    {
        private PortfolioFeatures ClaimedBy(Portfolio portfolio)
            => new(portfolio, featureRepository.EveryFeatureClaimedBy(portfolio.Id), false);

        public async Task<(SyncOutcome Outcome, HashSet<string> Downloaded, IReadOnlyList<Feature> Held)> RefreshFeatures(PortfolioOnItsConnection portfolio, bool fetchShapeChanged)
        {
            var downloadedFeatures = new List<Feature>();
            var featuresWithTransitions = new List<FeatureTransitionWriter.FeatureWithTransitions>();
            var syncedFeatures = new List<FeatureBlockedEvents.SyncedFeature>();

            // Read BEFORE the Replace below rewrites who holds what: what the portfolio already stores is
            // the resolver's input, and an empty or unstamped set is what keeps an upgraded instance on the
            // full path for one cycle.
            var claimed = ClaimedBy(portfolio.Portfolio);
            var storedFeatures = claimed.All.ToList();

            var fetch = await featureDownload.ResolveRemoteFeatureFetch(portfolio, storedFeatures, fetchShapeChanged);

            foreach (var feature in fetch.Features)
            {
                // Read the PRE-UPDATE per-portfolio blocked verdict BEFORE AddOrUpdateFeature mutates the
                // persisted feature in place - otherwise the prior state is destroyed
                // before the rising/falling edge can be observed.
                var existingFeature = featureRepository.FeatureWithReferenceId(feature.ReferenceId);

                // Only the holder's refresh writes an item. This unit still claims it below, since its query returns it.
                if (existingFeature != null && existingFeature.IsHeldByAnotherUpperUnitThan(portfolio.Portfolio.Id))
                {
                    continue;
                }
                var wasObservedBeforeSync = existingFeature != null;
                var wasBlockedBeforeSync = existingFeature != null && featureBlockedEvents.IsBlocked(existingFeature, portfolio.Portfolio);

                var featureFromDatabase = storedFeatureUpdate.AddOrUpdateFeature(feature, existingFeature);

                downloadedFeatures.Add(featureFromDatabase);
                featuresWithTransitions.Add(new FeatureTransitionWriter.FeatureWithTransitions(featureFromDatabase, feature.SyncedTransitions, feature.TransitionsAreItsWholeHistory));

                // Parent features are captured through RefreshParentFeatures and never emit blocked
                // spells - exclude them from the eligible edge-detection set.
                if (!featureFromDatabase.IsParentFeature)
                {
                    syncedFeatures.Add(new FeatureBlockedEvents.SyncedFeature(featureFromDatabase, wasObservedBeforeSync, wasBlockedBeforeSync));
                }
            }

            var featuresTheQueryStillReturns = TheFeaturesTheQueryStillReturns(fetch.StillOnTheTracker, downloadedFeatures);

            // The whole surviving set, not the downloads: a Feature nobody had to download this cycle is
            // still one this portfolio holds. A Feature left in no portfolio is deleted by the
            // orphaned-Feature cleanup the updater runs, unless a Feature in a portfolio names it as its parent.
            var nowClaimed = featureOrdering.Order(featuresTheQueryStillReturns).Distinct().ToList();
            claimed.Replace(nowClaimed);

            await featureRepository.Save();

            var events = new List<IDomainEvent>();
            var nowHeld = await TakeWhatNobodyHoldsAndLetGoOfTheRest(portfolio.Portfolio, nowClaimed, events);

            // Edge detection runs in the SAME second pass as SyncFeatureStateTransitions because feature.Id
            // is 0 until the Save above — the FeatureBlocked/Unblocked events must carry the persisted id.
            featuresWithTransitions.ForEach(featureTransitionWriter.SyncFeatureStateTransitions);

            foreach (var syncedFeature in syncedFeatures)
            {
                events.AddRange(featureBlockedEvents.CollectFeatureBlockedEvents(portfolio.Portfolio, syncedFeature));
            }

            await featureTransitionWriter.Save();
            await featureRepository.Save();

            await featureBlockedEvents.PublishDomainEvents(events);

            await featureBlockedEvents.SweepDepartedFeatureSpells(portfolio.Portfolio, featuresTheQueryStillReturns);

            return (fetch.Outcome, fetch.Features.Select(feature => feature.ReferenceId).ToHashSet(StringComparer.Ordinal), nowHeld);
        }

        /// <summary>
        /// The unit lets go of every item it held that its query no longer returns, and takes every returned item nobody
        /// holds. Items another unit holds stay with that unit. Returns what the unit holds afterwards.
        /// </summary>
        private async Task<List<Feature>> TakeWhatNobodyHoldsAndLetGoOfTheRest(Portfolio upperUnit, List<Feature> nowClaimed, List<IDomainEvent> events)
        {
            foreach (var left in featureRepository.EveryFeatureOfPortfolio(upperUnit.Id).Where(held => !nowClaimed.Contains(held)).Select(held => held.Id))
            {
                if (await itemHolders.Release(left, upperUnit.Id, CancellationToken.None))
                {
                    events.Add(new ItemLeftUpperUnit(left, UnitId.ForPortfolio(upperUnit.Id)));
                }
            }

            var nowHeld = new List<Feature>();
            foreach (var returned in nowClaimed)
            {
                if (await itemHolders.TakeIfUnheld(returned.Id, upperUnit.Id, CancellationToken.None))
                {
                    nowHeld.Add(returned);
                }
            }

            return nowHeld;
        }

        /// <summary>
        /// The portfolio's Feature set, resolved against storage from the reference ids the query still
        /// returns. A cycle that downloads only what moved still holds everything the query answers with,
        /// and Replace drops the Portfolio from every Feature it is not handed - so handing it the downloads
        /// would drop every quiet Feature's claim and let the orphaned-Feature cleanup delete the row.
        /// Resolution goes through the repository rather than through the portfolio's own collection,
        /// because a Feature another portfolio's cycle already stored is stored and still new to this one.
        /// </summary>
        private List<Feature> TheFeaturesTheQueryStillReturns(List<string> stillOnTheTracker, List<Feature> downloadedFeatures)
        {
            var downloadedByReferenceId = new Dictionary<string, Feature>();
            foreach (var downloaded in downloadedFeatures)
            {
                downloadedByReferenceId.TryAdd(downloaded.ReferenceId, downloaded);
            }

            var survivors = new List<Feature>();
            foreach (var referenceId in stillOnTheTracker)
            {
                // Just downloaded wins over a lookup: until the save below, a Feature this cycle added is
                // tracked but not yet answerable by a query.
                var survivor = downloadedByReferenceId.TryGetValue(referenceId, out var justDownloaded)
                    ? justDownloaded
                    : featureRepository.FeatureWithReferenceId(referenceId);

                if (survivor != null)
                {
                    survivors.Add(survivor);
                }
            }

            return survivors;
        }
    }
}
