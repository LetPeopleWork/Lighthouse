using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The Features of a size chart as far as the reader may open them, and those left out, which an answer may count but
    /// never show.
    /// </summary>
    public sealed record FeatureSizes(IReadOnlyList<SizedFeature> Items, IReadOnlyList<Feature> LeftOut, UnitsOpenToReader OpenToReader);
}
