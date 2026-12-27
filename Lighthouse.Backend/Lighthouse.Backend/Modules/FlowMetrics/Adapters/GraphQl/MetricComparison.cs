using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>A metric of this period next to the period before it, in the words the reader sees.</summary>
    public sealed record MetricComparison(
        TrendDirection Direction,
        string MetricLabel,
        string? CurrentLabel,
        string? CurrentValue,
        string? PreviousLabel,
        string? PreviousValue,
        string? PercentageDelta,
        IReadOnlyList<ComparisonDetail>? DetailRows)
    {
        public static MetricComparison Of(InfoWidgetComparisonDto comparison) => new(
            TrendDirections.Named(comparison.Direction),
            comparison.MetricLabel,
            comparison.CurrentLabel,
            comparison.CurrentValue,
            comparison.PreviousLabel,
            comparison.PreviousValue,
            comparison.PercentageDelta,
            comparison.DetailRows?.Select(row => new ComparisonDetail(row.Label, row.CurrentValue, row.PreviousValue)).ToList());
    }
}
