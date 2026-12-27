using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The items a unit started in the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class ArrivalsFields
    {
        [Cost(10)]
        [SafeToCompress]
        public ItemsPerDay GetArrivals([Parent] FlowMetricsOfRange range, MeasuredUnits units, ItemsPerDayReader itemsPerDay)
            => itemsPerDay.Started(range.UnitAmong(units), range.Start, range.End);

        [Cost(10)]
        [SafeToCompress]
        public MetricTotal GetArrivalsComparison([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => MetricTotal.Of(metrics.ArrivalsComparison(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
