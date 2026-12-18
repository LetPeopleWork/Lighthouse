using Lighthouse.Backend.Models.Events;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    public record UnitItemsRefreshed(int UnitId) : IDomainEvent;
}
