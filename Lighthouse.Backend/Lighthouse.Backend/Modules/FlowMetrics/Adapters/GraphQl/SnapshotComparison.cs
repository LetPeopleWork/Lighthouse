using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>A number on the last day of the range, next to the same number on the day before the range.</summary>
    public sealed record SnapshotComparison(int Count, MetricComparison Comparison)
    {
        public static SnapshotComparison Of(WipOverviewInfoDto wip) => new(wip.Count, MetricComparison.Of(wip.Comparison));

        public static SnapshotComparison Of(TotalWorkItemAgeInfoDto age) => new(age.TotalAge, MetricComparison.Of(age.Comparison));
    }
}
