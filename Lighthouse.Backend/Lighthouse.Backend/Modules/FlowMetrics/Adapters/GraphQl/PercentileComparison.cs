using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The percentiles of this period, and how they compare with the period before it.</summary>
    public sealed record PercentileComparison(IReadOnlyList<PercentileAnswer> Percentiles, MetricComparison Comparison)
    {
        public static PercentileComparison Of(CycleTimePercentilesInfoDto percentiles) => new(
            [.. percentiles.Percentiles.Select(percentile => new PercentileAnswer(percentile.Percentile, percentile.Value))],
            MetricComparison.Of(percentiles.Comparison));

        public static PercentileComparison Of(FeatureSizePercentilesInfoDto percentiles) => new(
            [.. percentiles.Percentiles.Select(percentile => new PercentileAnswer(percentile.Percentile, percentile.Value))],
            MetricComparison.Of(percentiles.Comparison));
    }
}
