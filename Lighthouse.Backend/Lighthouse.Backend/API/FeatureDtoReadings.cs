using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;

namespace Lighthouse.Backend.API
{
    /// <summary>What a request read once for all of its Features, which each Feature's DTO then draws on.</summary>
    internal sealed record FeatureDtoReadings(
        IReadOnlyList<BlackoutPeriod> BlackoutPeriods,
        UnitsOpenToReader OpenToReader,
        IReadOnlyDictionary<int, int> Positions,
        DependenciesAsRead Dependencies);
}
