using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The lists of items of one unit, as rows.</summary>
    public class ItemListReader(FlowItemReader flowItems, IBlockedHistoryQuery blockedHistory, IUpperUnitItems upperUnitItems)
    {
        /// <summary>
        /// The items in progress on the day, each with its age, state and blocked reading of that day. Only an upper
        /// unit records the state an item held; a leaf unit's rows keep today's. Each row comes with its item, for a
        /// caller that answers more about it than a row holds.
        /// </summary>
        public IReadOnlyList<(WorkItemBase Item, FlowItem Row)> InProgressOn(UnitOnItsConnection unit, DateTime asOfDate)
        {
            var readings = blockedHistory.InProgressAsOf(unit.Unit, asOfDate);
            var statesThen = StatesOn(asOfDate, unit.Unit, readings);
            var day = DateOnly.FromDateTime(asOfDate);

            return
            [
                .. readings.Zip(
                    flowItems.RowsAsRead(unit, readings),
                    (reading, row) => (reading.Item, row.InState(statesThen.GetValueOrDefault(row.Id)).OnDay(day))),
            ];
        }

        private IReadOnlyDictionary<int, StateAsOf> StatesOn(DateTime asOfDate, Unit unit, IReadOnlyList<BlockedItemReading> readings)
            => unit is Portfolio upperUnit
                ? upperUnitItems.StatesOn(asOfDate, upperUnit, [.. readings.Select(reading => (Feature)reading.Item)])
                : new Dictionary<int, StateAsOf>();
    }
}
