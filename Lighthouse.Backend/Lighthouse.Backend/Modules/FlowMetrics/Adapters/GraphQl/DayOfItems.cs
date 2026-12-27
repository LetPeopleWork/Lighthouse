namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The items of one day, by their ids.</summary>
    public sealed record DayOfItems(IReadOnlyList<int> ItemIds);
}
