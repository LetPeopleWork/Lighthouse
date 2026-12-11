namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    public sealed record ForecastThroughputStatus(Throughput Throughput, bool FilterApplied, string? ExcludedSummary, bool HasSufficientData = true);
}
