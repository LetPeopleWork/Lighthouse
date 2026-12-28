using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>One answered chart, with what it takes to read the items behind its points when they are asked for.</summary>
    public sealed record ProcessBehaviourOfMetric(FlowMetricsOfRange Range, ProcessBehaviorMetricType Metric, ProcessBehaviourChart Chart);
}
