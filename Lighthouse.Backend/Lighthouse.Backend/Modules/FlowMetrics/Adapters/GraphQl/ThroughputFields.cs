using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The items a unit finished in the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class ThroughputFields
    {
        [Cost(10)]
        [SafeToCompress]
        public ItemsPerDay GetThroughput([Parent] FlowMetricsOfRange range, MeasuredUnits units, ItemsPerDayReader itemsPerDay, ThroughputViewChoice view = ThroughputViewChoice.Unfiltered)
            => itemsPerDay.Throughput(range.UnitAmong(units), range.Start, range.End, view.ToThroughputView());

        [Cost(10)]
        [SafeToCompress]
        public MetricTotal GetThroughputComparison([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => MetricTotal.Of(metrics.ThroughputComparison(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
