using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public enum ProcessBehaviourMetric
    {
        Throughput,
        Arrivals,
        WorkInProgress,
        TotalWorkItemAge,
        CycleTime,
        FeatureSize,
    }

    internal static class ProcessBehaviourMetrics
    {
#pragma warning disable CS8524 // Every named metric has an arm, so a new one stops the build; an int cast outside the enum is no metric.
        public static ProcessBehaviorMetricType ToMetricType(this ProcessBehaviourMetric metric) => metric switch
        {
            ProcessBehaviourMetric.Throughput => ProcessBehaviorMetricType.Throughput,
            ProcessBehaviourMetric.Arrivals => ProcessBehaviorMetricType.Arrivals,
            ProcessBehaviourMetric.WorkInProgress => ProcessBehaviorMetricType.Wip,
            ProcessBehaviourMetric.TotalWorkItemAge => ProcessBehaviorMetricType.WorkItemAge,
            ProcessBehaviourMetric.CycleTime => ProcessBehaviorMetricType.CycleTime,
            ProcessBehaviourMetric.FeatureSize => ProcessBehaviorMetricType.FeatureSize,
        };
#pragma warning restore CS8524
    }
}
