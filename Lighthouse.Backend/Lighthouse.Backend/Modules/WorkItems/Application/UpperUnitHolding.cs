using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>
    /// What an upper unit's refresh changes about which items it claims and holds: it claims what its query returns, lets
    /// go of every item it held that the query no longer returns, and takes every returned item nobody holds. Items
    /// another unit holds stay with that unit.
    /// </summary>
    public class UpperUnitHolding(IFeatureRepository featureRepository, IFeatureOrdering featureOrdering, IItemHolders itemHolders)
    {
        public PortfolioFeatures ClaimedBy(Portfolio upperUnit)
            => new(upperUnit, featureRepository.EveryFeatureClaimedBy(upperUnit.Id), false);

        /// <returns>What the unit holds afterwards, in forecast order. An item it let go of adds an event to <paramref name="events"/>.</returns>
        public async Task<List<Feature>> Settle(Portfolio upperUnit, PortfolioFeatures claimed, IEnumerable<Feature> returned, List<IDomainEvent> events)
        {
            // The whole surviving set, not the downloads: a Feature nobody had to download this cycle is still one this
            // unit's query returns. A Feature left in no unit is deleted by the orphaned-Feature cleanup the updater runs,
            // unless a Feature in a unit names it as its parent.
            var nowClaimed = featureOrdering.Order(returned).Distinct().ToList();
            claimed.Replace(nowClaimed);

            await featureRepository.Save();

            await LetGoOfWhatItNoLongerClaims(upperUnit, nowClaimed, events);
            return await TakeWhatNobodyElseHolds(upperUnit, nowClaimed);
        }

        private async Task LetGoOfWhatItNoLongerClaims(Portfolio upperUnit, List<Feature> nowClaimed, List<IDomainEvent> events)
        {
            var noLongerClaimed = featureRepository.EveryFeatureOfPortfolio(upperUnit.Id).Where(held => !nowClaimed.Contains(held)).Select(held => held.Id);
            foreach (var left in noLongerClaimed)
            {
                if (await itemHolders.Release(left, upperUnit.Id, CancellationToken.None))
                {
                    events.Add(new ItemLeftUpperUnit(left, UnitId.ForPortfolio(upperUnit.Id)));
                }
            }
        }

        private async Task<List<Feature>> TakeWhatNobodyElseHolds(Portfolio upperUnit, List<Feature> nowClaimed)
        {
            var nowHeld = new List<Feature>();
            foreach (var item in nowClaimed)
            {
                if (await itemHolders.TakeIfUnheld(item.Id, upperUnit.Id, CancellationToken.None))
                {
                    nowHeld.Add(item);
                }
            }

            return nowHeld;
        }
    }
}
