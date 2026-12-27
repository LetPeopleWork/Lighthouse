using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class ItemsPerDayReader(
        IThroughputViewQuery throughputView,
        IUnitThroughput unitThroughput,
        IUnitMetrics unitMetrics,
        IChartBlackoutDays blackoutDays,
        FlowItemReader flowItems)
    {
        /// <param name="view">Only a leaf unit has a forecast filter, so for any other unit the view changes nothing.</param>
        public ItemsPerDay Throughput(UnitOnItsConnection unit, DateTime from, DateTime to, ThroughputView view)
        {
            var throughput = unit.Unit is Team leafUnit
                ? throughputView.Throughput(leafUnit, from, to, view)
                : unitThroughput.Of(unit.Unit, from, to);

            return PerDay(throughput.ItemsPerDay, items => flowItems.Rows(unit, items), from, to);
        }

        public ItemsPerDay Started(UnitOnItsConnection unit, DateTime from, DateTime to)
            => PerDay(DaysOf(unitMetrics.StartedItems(unit.Unit, from, to)), items => flowItems.Rows(unit, items), from, to);

        /// <summary>
        /// An item still open at the end of the range is aged to that day rather than to today. Items that closed
        /// inside the range are listed too, on the days they were open.
        /// </summary>
        public ItemsPerDay InProgress(UnitOnItsConnection unit, DateTime from, DateTime to)
            => PerDay(DaysOf(unitMetrics.WorkInProgressOverTime(unit.Unit, from, to)), items => flowItems.RowsOnDay(unit, items, DateOnly.FromDateTime(to)), from, to);

        private ItemsPerDay PerDay(IReadOnlyList<IReadOnlyList<WorkItemBase>> days, Func<IEnumerable<WorkItemBase>, IReadOnlyList<FlowItem>> rowsOf, DateTime from, DateTime to)
            => ItemsPerDay.Of(
                rowsOf(days.SelectMany(items => items)),
                [.. days.Select(items => items.Select(item => item.Id).ToList())],
                blackoutDays.DayIndices(from, to));

        private static List<IReadOnlyList<WorkItemBase>> DaysOf(RunChartData data)
            => [.. data.WorkItemsPerUnitOfTime.OrderBy(day => day.Key).Select(day => day.Value)];
    }
}
