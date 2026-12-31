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
        /// <summary>The blocked spells to open and close, judged for every feature the unit holds once the features are stored.</summary>
        public List<IDomainEvent> CollectFeatureBlockedEvents(Portfolio upperUnit, List<Feature> heldFeatures)
        {
            var changes = BlockedSpellChanges<Feature>.Of(heldFeatures, feature => blockedItemService.IsBlocked(feature, upperUnit), featureBlockedTransitionRepository.GetOpenSpellsForPortfolio(upperUnit.Id).Keys);

            return
            [
                .. changes.ToOpen.Select(feature => new FeatureBlocked(feature.Id, upperUnit.Id, feature.State, LevelId.Of(upperUnit))),
                .. changes.ToClose.Select(feature => new FeatureUnblocked(feature.Id, upperUnit.Id)),
            ];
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
