using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>What the claims and the transition writer each need of the Features an upper unit's refresh wrote.</summary>
    internal sealed record UpperItemsSynced(
        List<Feature> Downloaded,
        List<FeatureTransitionWriter.FeatureWithTransitions> WithTransitions);
}
