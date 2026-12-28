using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The process behaviour chart of one unit for one metric, and the items behind its points.</summary>
    public class ProcessBehaviourReader(
        IUnitMetrics unitMetrics,
        IThroughputViewQuery throughputView,
        IUnitSizeMetrics sizeMetrics,
        IChartBlackoutDays blackoutDays,
        ItemListReader itemList,
        FlowItemReader flowItems,
        ItemSizes itemSizes)
    {
        public static bool IsMissingOnTheLevel(ProcessBehaviorMetricType metric, bool onALeafUnit)
            => onALeafUnit && metric == ProcessBehaviorMetricType.FeatureSize;

        /// <summary>
        /// The chart with its blackout days marked. Null when the level of the unit does not have the metric. Only a
        /// leaf unit has a forecast filter, so the view changes nothing but the Throughput of a leaf unit.
        /// </summary>
        public ProcessBehaviourChart? Chart(Unit unit, ProcessBehaviorMetricType metric, ThroughputView view, DateTime from, DateTime to)
            => IsMissingOnTheLevel(metric, unit is Team) ? null : blackoutDays.Annotate(Calculated(unit, metric, view, from, to), from, to);

        /// <summary>The chart of how big the items are, which only an upper unit has, with its blackout days marked.</summary>
        public ProcessBehaviourChart FeatureSizeChart(Portfolio upperUnit, DateTime from, DateTime to)
            => blackoutDays.Annotate(sizeMetrics.ProcessBehaviour(upperUnit, from, to), from, to);

        /// <summary>
        /// One row for each item a point of the chart names, read from what the metric counts. An item that is no longer
        /// stored has no row. An item still open is aged to the end of the range rather than to today.
        /// </summary>
        public IReadOnlyList<FlowItem> ItemsBehind(UnitOnItsConnection unit, ProcessBehaviorMetricType metric, ProcessBehaviourChart chart, DateTime from, DateTime to)
        {
            var named = chart.DataPoints.SelectMany(point => point.WorkItemIds).ToHashSet();
            if (named.Count == 0)
            {
                return [];
            }

            return metric switch
            {
                ProcessBehaviorMetricType.Throughput or ProcessBehaviorMetricType.CycleTime
                    => [.. itemList.Closed(unit, from, to).Where(entry => named.Contains(entry.Item.Id)).Select(entry => entry.Row)],
                ProcessBehaviorMetricType.Arrivals
                    => flowItems.Rows(unit, Named(unitMetrics.StartedItems(unit.Unit, from, to), named)),
                ProcessBehaviorMetricType.Wip or ProcessBehaviorMetricType.WorkItemAge
                    => flowItems.RowsOnDay(unit, Named(unitMetrics.WorkInProgressOverTime(unit.Unit, from, to), named), DateOnly.FromDateTime(to)),
                ProcessBehaviorMetricType.FeatureSize
                    => SizedRows(unit, [.. sizeMetrics.ForSizeChart(unit.Unit, from, to).Where(feature => named.Contains(feature.Id))]),
                _ => throw Unknown(metric),
            };
        }

        private List<FlowItem> SizedRows(UnitOnItsConnection unit, List<Feature> features)
        {
            var sizes = itemSizes.OfNow(features).ToDictionary(size => size.Key.Id, size => size.Value);
            return [.. flowItems.Rows(unit, features).Select(row => row.Sized(sizes[row.Id]))];
        }

        private ProcessBehaviourChart Calculated(Unit unit, ProcessBehaviorMetricType metric, ThroughputView view, DateTime from, DateTime to)
            => metric switch
            {
                ProcessBehaviorMetricType.Throughput => unit is Team leafUnit
                    ? throughputView.ProcessBehaviour(leafUnit, from, to, view)
                    : unitMetrics.ThroughputProcessBehaviour(unit, from, to),
                ProcessBehaviorMetricType.Arrivals => unitMetrics.ArrivalsProcessBehaviour(unit, from, to),
                ProcessBehaviorMetricType.Wip => unitMetrics.WipProcessBehaviour(unit, from, to),
                ProcessBehaviorMetricType.WorkItemAge => unitMetrics.TotalWorkItemAgeProcessBehaviour(unit, from, to),
                ProcessBehaviorMetricType.CycleTime => unitMetrics.CycleTimeProcessBehaviour(unit, from, to),
                ProcessBehaviorMetricType.FeatureSize => sizeMetrics.ProcessBehaviour((Portfolio)unit, from, to),
                _ => throw Unknown(metric),
            };

        private static IEnumerable<WorkItemBase> Named(RunChartData days, HashSet<int> named)
            => days.WorkItemsPerUnitOfTime.OrderBy(day => day.Key).SelectMany(day => day.Value).Where(item => named.Contains(item.Id));

        private static ArgumentOutOfRangeException Unknown(ProcessBehaviorMetricType metric)
            => new(nameof(metric), metric, $"No process behaviour chart is known for this metric. Add it to {nameof(ProcessBehaviourReader)}.");
    }
}
