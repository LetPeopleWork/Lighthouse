using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>One number over the range, next to the same number of the period right before it.</summary>
    public sealed record MetricTotal(int Total, double DailyAverage, MetricComparison Comparison)
    {
        public static MetricTotal Of(ThroughputInfoDto throughput)
            => new(throughput.Total, throughput.DailyAverage, MetricComparison.Of(throughput.Comparison));

        public static MetricTotal Of(ArrivalsInfoDto arrivals)
            => new(arrivals.Total, arrivals.DailyAverage, MetricComparison.Of(arrivals.Comparison));
    }
}
