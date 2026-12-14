using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class FeatureBlockedEvents(
        IBlockedItemService blockedItemService,
        IFeatureBlockedTransitionRepository featureBlockedTransitionRepository,
        IDomainEventDispatcher domainEventDispatcher)
    {
        public sealed record SyncedFeature(Feature PersistedFeature, bool WasObservedBeforeSync, bool WasBlockedBeforeSync);

        public bool IsBlocked(Feature feature, Portfolio portfolio) => blockedItemService.IsBlocked(feature, portfolio);

        public List<IDomainEvent> CollectFeatureBlockedEvents(Portfolio portfolio, SyncedFeature syncedFeature)
        {
            var feature = syncedFeature.PersistedFeature;
            var events = new List<IDomainEvent>();

            // A feature already blocked the first time capture sees it opens no spell. Without an earlier
            // not-blocked reading there is no moment when it became blocked, and inventing one would date
            // the spell from whenever this instance happened to start looking.
            if (!syncedFeature.WasObservedBeforeSync)
            {
                return events;
            }

            var isBlockedNow = blockedItemService.IsBlocked(feature, portfolio);

            if (!syncedFeature.WasBlockedBeforeSync && isBlockedNow)
            {
                events.Add(new FeatureBlocked(feature.Id, portfolio.Id, feature.State, LevelId.Of(portfolio)));
            }
            else if (syncedFeature.WasBlockedBeforeSync && !isBlockedNow)
            {
                events.Add(new FeatureUnblocked(feature.Id, portfolio.Id));
            }

            return events;
        }

        public async Task SweepDepartedFeatureSpells(Portfolio portfolio, List<Feature> refreshedFeatures)
        {
            // Empty-refresh guard: a transient connector failure returning zero features must not
            // silently close every open spell. A portfolio genuinely holding zero features has no open
            // spells, so skipping the sweep is free.
            if (refreshedFeatures.Count == 0)
            {
                return;
            }

            var refreshedFeatureIds = refreshedFeatures.Select(f => f.Id).ToHashSet();
            var openSpells = featureBlockedTransitionRepository.GetOpenSpellsForPortfolio(portfolio.Id);

            var departedEvents = openSpells
                .Where(spell => !refreshedFeatureIds.Contains(spell.Key))
                .Select(spell => (IDomainEvent)new FeatureUnblocked(spell.Key, portfolio.Id))
                .ToList();

            await PublishDomainEvents(departedEvents);
        }

        public async Task PublishDomainEvents(IReadOnlyList<IDomainEvent> events)
        {
            foreach (var domainEvent in events)
            {
                await PublishDomainEvent(domainEvent);
            }
        }

        private async Task PublishDomainEvent(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case FeatureBlocked featureBlocked:
                    await domainEventDispatcher.PublishAsync(featureBlocked, CancellationToken.None);
                    break;
                case FeatureUnblocked featureUnblocked:
                    await domainEventDispatcher.PublishAsync(featureUnblocked, CancellationToken.None);
                    break;
                case ItemLeftUpperUnit itemLeft:
                    await domainEventDispatcher.PublishAsync(itemLeft, CancellationToken.None);
                    break;
            }
        }
    }
}
