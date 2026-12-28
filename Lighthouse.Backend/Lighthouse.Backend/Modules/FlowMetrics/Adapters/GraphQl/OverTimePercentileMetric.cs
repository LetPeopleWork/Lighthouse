using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public enum OverTimePercentileMetric
    {
        CycleTime,
        WorkItemAge,
    }

    internal static class OverTimePercentileMetrics
    {
#pragma warning disable CS8524 // Every named metric has an arm, so a new one stops the build; an int cast outside the enum is no metric.
        public static MetricType ToMetricType(this OverTimePercentileMetric metric) => metric switch
        {
            OverTimePercentileMetric.CycleTime => MetricType.CycleTime,
            OverTimePercentileMetric.WorkItemAge => MetricType.WorkItemAge,
        };
#pragma warning restore CS8524
    }
}
