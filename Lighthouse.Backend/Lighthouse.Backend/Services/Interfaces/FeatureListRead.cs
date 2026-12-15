using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Services.Interfaces
{
    /// <summary>What one read of a list worked out. Turning it into the rows of an answer is the caller's.</summary>
    public sealed record FeatureListRead(
        IReadOnlyList<Feature> Features,
        HashSet<int> ReadablePortfolioIds,
        IReadOnlyDictionary<int, int> Positions,
        IReadOnlyDictionary<int, FeatureMoveVerdict> Verdicts,
        DependenciesAsRead Dependencies,
        IReadOnlyList<FeatureParent> Parents,
        IReadOnlyList<LeafUnitAtWork> ActiveWork,
        IReadOnlyList<ItemHeldElsewhere> HeldElsewhere,
        int? WithoutParent = null);
}
