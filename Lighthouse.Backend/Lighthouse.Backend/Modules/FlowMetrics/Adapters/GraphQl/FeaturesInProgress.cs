using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The Features a leaf unit had in progress on a day, and how many of them the reader may not open.</summary>
    public sealed record FeaturesInProgress(IReadOnlyList<FlowItem> Items, int HiddenCount);
}
