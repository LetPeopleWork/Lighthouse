using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>One Feature of a size chart, sized, blocked and estimated as the level of its unit says.</summary>
    public sealed record SizedFeature(Feature Feature, int Size, bool IsBlocked, FlowItemEstimate? Estimate);
}
