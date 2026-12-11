using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    public sealed record ForecastThroughputStatus(Throughput Throughput, bool FilterApplied, string? ExcludedSummary, bool HasSufficientData = true);
}
