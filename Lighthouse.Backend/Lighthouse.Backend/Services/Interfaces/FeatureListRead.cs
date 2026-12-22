using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Services.Interfaces
{
    /// <summary>
    /// What one read of a list worked out. Turning it into the rows of an answer is the caller's. ReadableAmong answers, for the
    /// units a caller finds only while building the rows (the units below an item), which of them the reader may open; without
    /// it, the units the listed items sit in are the ones that count. ReadableTeamsAmong answers the same for Teams, and is never left
    /// out: a list that does not ask would name every Team. ActiveThroughUnreadableTeams holds the reference ids of the
    /// items a Team the reader may not read is at work under, so they show as active without naming that Team.
    /// </summary>
    public sealed record FeatureListRead(
        IReadOnlyList<Feature> Features,
        HashSet<int> ReadableUpperUnitIds,
        IReadOnlyDictionary<int, int> Positions,
        IReadOnlyDictionary<int, FeatureMoveVerdict> Verdicts,
        DependenciesAsRead Dependencies,
        IReadOnlyList<FeatureParent> Parents,
        IReadOnlyList<LeafUnitAtWork> ActiveWork,
        IReadOnlyList<ItemHeldElsewhere> HeldElsewhere,
        Func<IEnumerable<int>, Task<HashSet<int>>> ReadableTeamsAmong,
        int? WithoutParent = null,
        Func<IEnumerable<int>, Task<HashSet<int>>>? ReadableAmong = null,
        IReadOnlyList<string>? ActiveThroughUnreadableTeams = null);
}
