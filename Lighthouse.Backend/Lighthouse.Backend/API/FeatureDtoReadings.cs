using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;

namespace Lighthouse.Backend.API
{
    /// <summary>What a request read once for all of its Features, which each Feature's DTO then draws on.</summary>
    internal sealed record FeatureDtoReadings(
        IReadOnlyList<BlackoutPeriod> BlackoutPeriods,
        UnitNames UnitNames,
        HashSet<int> ReadableUpperUnitIds,
        IReadOnlyDictionary<int, int> Positions,
        DependenciesAsRead Dependencies,
        HashSet<int>? ReadableUnitsBelowIds = null);
}
