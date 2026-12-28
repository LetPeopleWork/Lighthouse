using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Staleness;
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

        /// <summary>
        /// One row per reading, blocked as the reading says: the rule set of the unit is not asked again, and a past
        /// day keeps what was recorded for it.
        /// </summary>
        public IReadOnlyList<FlowItem> RowsAsRead(UnitOnItsConnection unit, IEnumerable<BlockedItemReading> readings)
            => [.. readings.Select(reading => RowOf(unit, reading.Item, reading.IsBlocked, reading.BlockedSince))];

        /// <summary>One row per Feature of a size chart, sized, blocked and estimated as the chart says.</summary>
        public IReadOnlyList<FlowItem> RowsOfSized(UnitOnItsConnection unit, IReadOnlyList<SizedFeature> features)
            => [.. features.Select(sized => RowOf(unit, sized.Feature, sized.IsBlocked, blockedSince: null).Sized(sized.Size).WithEstimate(sized.Estimate))];

        /// <summary>One row per Feature a leaf unit works on, sized and blocked as read, and judged by no rule for staleness.</summary>
        public IReadOnlyList<FlowItem> RowsOfWorkedOn(IReadOnlyList<SizedFeature> features)
            => [.. features.Select(sized => FlowItem.Of(sized.Feature, clock).Blocked(sized.IsBlocked, since: null).Sized(sized.Size))];

        /// <summary>The row of one item, as it is today.</summary>
        public FlowItem RowOf(UnitOnItsConnection unit, WorkItemBase item)
            => RowOf(unit, item, IsBlocked(unit.Unit, item), blockedSince: null);

        private FlowItem RowOf(UnitOnItsConnection unit, WorkItemBase item, bool isBlocked, DateTime? blockedSince)
            => FlowItem.Of(item, clock)
                .Blocked(isBlocked, blockedSince)
                .JudgedBy(StalenessPolicy.For(unit.Unit))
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
