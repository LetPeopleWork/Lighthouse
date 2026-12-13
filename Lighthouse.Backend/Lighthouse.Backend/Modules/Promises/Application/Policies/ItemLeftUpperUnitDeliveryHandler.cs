using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Promises.Application.Policies
{
    /// <summary>
    /// An item that leaves an upper unit leaves the Deliveries that unit still works towards. An archived Delivery keeps
    /// it, because it records what the Delivery held when it was closed.
    /// </summary>
    public class ItemLeftUpperUnitDeliveryHandler(IDeliveryRepository deliveries, ILogger<ItemLeftUpperUnitDeliveryHandler> logger)
        : IDomainEventHandler<ItemLeftUpperUnit>
    {
        public async Task HandleAsync(ItemLeftUpperUnit domainEvent, CancellationToken cancellationToken)
        {
            var removed = await deliveries.RemoveItemFromActiveDeliveriesOf(domainEvent.ItemId, domainEvent.Unit.Number, cancellationToken);
            if (removed > 0)
            {
                logger.LogInformation("Feature {FeatureId} left {DeliveryCount} active Deliveries of upper unit {UnitId} together with the unit", domainEvent.ItemId, removed, domainEvent.Unit.Number);
            }
        }
    }
}
