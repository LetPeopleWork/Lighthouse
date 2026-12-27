using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The rows of the items of one unit, with what only the unit can say about them.</summary>
    public class FlowItemReader(IBlockedItemService blockedItemService, ILighthouseClock clock)
    {
        /// <summary>
        /// One row per item, however often it is handed in: an item can be open on many days, and whether it is blocked
        /// takes the whole rule set of the unit to answer.
        /// </summary>
        public IReadOnlyList<FlowItem> Rows(UnitOnItsConnection unit, IEnumerable<WorkItemBase> items)
            => [.. items.DistinctBy(item => item.Id).Select(item => RowOf(unit, item))];

        /// <summary>
        /// The rows with the age the open items had on that day. A closed item keeps the age every other answer gives
        /// it, which is none: counting to the day would count days after it was finished.
        /// </summary>
        public IReadOnlyList<FlowItem> RowsOnDay(UnitOnItsConnection unit, IEnumerable<WorkItemBase> items, DateOnly day)
            => [.. Rows(unit, items).Select(row => row.StateCategory == StateCategories.Doing ? row.OnDay(day) : row)];

        private FlowItem RowOf(UnitOnItsConnection unit, WorkItemBase item)
            => FlowItem.Of(item, clock)
                .Blocked(IsBlocked(unit.Unit, item), since: null)
                .WithEstimate(FlowItemEstimate.Of(unit, item));

        // The rule set for blocked items belongs to a unit and is judged against the kind of item that unit holds.
        private bool IsBlocked(Unit unit, WorkItemBase item) => (unit, item) switch
        {
            (Team leafUnit, WorkItem workItem) => blockedItemService.IsBlocked(workItem, leafUnit),
            (Portfolio upperUnit, Feature feature) => blockedItemService.IsBlocked(feature, upperUnit),
            _ => false,
        };
    }
}
