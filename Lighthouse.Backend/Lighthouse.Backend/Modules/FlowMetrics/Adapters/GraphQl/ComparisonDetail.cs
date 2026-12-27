namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>One line of a comparison that has several, such as one percentile.</summary>
    public sealed record ComparisonDetail(string Label, string CurrentValue, string PreviousValue);
}
