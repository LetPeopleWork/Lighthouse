using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The share within the Service Level Expectation day by day, beside the expectation set now.</summary>
    public sealed record WithinSleOverTime(int? CurrentSlePercentile, int? CurrentSleDays, int MinimumClosed, IReadOnlyList<WithinSleOfDay> Days)
    {
        public static WithinSleOverTime Of(WithinSleOverTimeDto history)
            => new(history.CurrentSlePercentile, history.CurrentSleDays, history.MinimumClosed, [.. history.Days.Select(WithinSleOfDay.Of)]);
    }
}
