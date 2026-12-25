using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// The percentiles every Cycle Time and size answer reports.
    /// </summary>
    public static class StandardPercentiles
    {
        public static IEnumerable<PercentileValue> BuildPercentiles(List<int> values) =>
        [
            new PercentileValue(50, PercentileCalculator.CalculatePercentile(values, 50)),
            new PercentileValue(70, PercentileCalculator.CalculatePercentile(values, 70)),
            new PercentileValue(85, PercentileCalculator.CalculatePercentile(values, 85)),
            new PercentileValue(95, PercentileCalculator.CalculatePercentile(values, 95)),
        ];

        public static IEnumerable<PercentileValue> PercentilesOrNone(List<int> values)
            => values.Count == 0 ? [] : BuildPercentiles(values);
    }
}
