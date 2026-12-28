using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The lists of items of one unit, as rows.</summary>
    public class ItemListReader(FlowItemReader flowItems, IBlockedHistoryQuery blockedHistory, ILeafUnitItems leafUnitItems, IUpperUnitItems upperUnitItems)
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

        /// <summary>
        /// The items blocked on the day, each blocked since what was recorded for it and as old as it is today.
        /// </summary>
        public IReadOnlyList<FlowItem> BlockedOn(UnitOnItsConnection unit, DateOnly day)
            => flowItems.RowsAsRead(unit, blockedHistory.BlockedItemsAt(unit.Unit, day).Select(reading => reading with { IsBlocked = true }));

        /// <summary>The rows of the unit's items with these ids, as they are today, by id.</summary>
        public IReadOnlyDictionary<int, FlowItem> Numbered(UnitOnItsConnection unit, IReadOnlyCollection<int> ids)
        {
            var items = UnitItems.OnTheLevelOf<IEnumerable<WorkItemBase>>(
                unit.Unit,
                leafUnit => leafUnitItems.Numbered(leafUnit, ids),
                upperUnit => upperUnitItems.Numbered(upperUnit, ids));

            return flowItems.Rows(unit, items).ToDictionary(row => row.Id);
        }

        /// <summary>
        /// The items closed between two days, each with every named Cycle Time it has a value for. With a definition,
        /// the items that reached the end state of that named Cycle Time in the range instead, closed or not. Each row
        /// comes with its item, for a caller that answers more about it than a row holds. With ids, rows are made for those
        /// items only, because a row costs a judgement of its item.
        /// </summary>
        public IReadOnlyList<(WorkItemBase Item, FlowItem Row)> Closed(UnitOnItsConnection unit, DateTime startDate, DateTime endDate, int? definitionId = null, IReadOnlySet<int>? onlyIds = null)
        {
            var closed = UnitItems.OnTheLevelOf<IEnumerable<(WorkItemBase Item, IReadOnlyList<NamedCycleTimeValue> Named)>>(
                unit.Unit,
                leafUnit => leafUnitItems.CycleTimeData(leafUnit, startDate, endDate, definitionId).Select(entry => ((WorkItemBase)entry.WorkItem, entry.NamedCycleTimes)),
                upperUnit => upperUnitItems.CycleTimeData(upperUnit, startDate, endDate, definitionId).Select(entry => ((WorkItemBase)entry.Feature, entry.NamedCycleTimes)));

            var listed = onlyIds is null ? closed : closed.Where(entry => onlyIds.Contains(entry.Item.Id));

            return [.. listed.Select(entry => (entry.Item, flowItems.RowOf(unit, entry.Item).WithNamedCycleTimes(entry.Named)))];
        }

        private IReadOnlyDictionary<int, StateAsOf> StatesOn(DateTime asOfDate, Unit unit, IReadOnlyList<BlockedItemReading> readings)
            => unit is Portfolio upperUnit
                ? upperUnitItems.StatesOn(asOfDate, upperUnit, [.. readings.Select(reading => (Feature)reading.Item)])
                : new Dictionary<int, StateAsOf>();
    }
}
