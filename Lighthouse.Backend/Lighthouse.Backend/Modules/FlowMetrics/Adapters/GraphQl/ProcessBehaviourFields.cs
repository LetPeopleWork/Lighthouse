using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How a metric of a unit behaved over the range, against its natural process limits.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class ProcessBehaviourFields
    {
        [Cost(10)]
        [SafeToCompress]
        public ProcessBehaviourOfMetric? GetProcessBehaviour([Parent] FlowMetricsOfRange range, MeasuredUnits units, ProcessBehaviourReader reader, ProcessBehaviourMetric metric, ThroughputViewChoice view = ThroughputViewChoice.Unfiltered)
            => reader.Chart(range.UnitAmong(units).Unit, metric.ToMetricType(), view.ToThroughputView(), range.Start, range.End) is { } chart
                ? new ProcessBehaviourOfMetric(range, metric.ToMetricType(), chart)
                : null;
    }
}
