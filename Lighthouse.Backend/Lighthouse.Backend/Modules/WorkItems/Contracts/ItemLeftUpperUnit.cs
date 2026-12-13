using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>The upper unit that held the item no longer does: its query stopped returning it.</summary>
    public record ItemLeftUpperUnit(int ItemId, UnitId Unit) : IDomainEvent;
}
