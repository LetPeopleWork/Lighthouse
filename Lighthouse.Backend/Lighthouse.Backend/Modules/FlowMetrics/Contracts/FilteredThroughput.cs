namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>What a Team's forecast filter leaves of a throughput, and what to tell the reader about it.</summary>
    public sealed record FilteredThroughput(Throughput Throughput, bool FilterApplied, string? ExcludedSummary);
}
