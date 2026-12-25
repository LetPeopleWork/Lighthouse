namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// The predictability score of one period, and whether the throughput it was forecast from holds any item.
    /// </summary>
    public sealed record PeriodScore(double Score, bool HasThroughput);
}
