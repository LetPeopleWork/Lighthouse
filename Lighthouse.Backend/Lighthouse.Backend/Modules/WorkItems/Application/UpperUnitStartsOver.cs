using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public sealed class UpperUnitStartsOver(UpperUnitHolding holding, FeatureBlockedEvents domainEvents) : IUpperUnitStartsOver
    {
        public async Task LetGoOfEveryItem(Portfolio upperUnit)
        {
            var events = new List<IDomainEvent>();
            await holding.Settle(upperUnit, holding.ClaimedBy(upperUnit), [], events);
            await domainEvents.PublishDomainEvents(events);
        }
    }
}
