namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The number of blocked items a unit had on one day.</summary>
    public record BlockedCountPoint(DateOnly Day, int BlockedCount);
}
