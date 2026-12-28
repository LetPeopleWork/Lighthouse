using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The rows of the Features the reader may open, and how many were left out.</summary>
    public sealed record ListedFeatureSizes(IReadOnlyList<FlowItem> Items, int HiddenCount);
}
