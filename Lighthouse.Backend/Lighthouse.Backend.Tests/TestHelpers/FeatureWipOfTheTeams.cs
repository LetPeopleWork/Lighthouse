using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A plan built straight from rows takes each Team's Feature WIP as the forecast reads it from the Team's leaf
    /// capacity; this reads it from the capacity the leaf-capacity double answers for every Team of the rows.
    /// </summary>
    public static class FeatureWipOfTheTeams
    {
        public static IReadOnlyDictionary<int, FeatureWip> In(IEnumerable<SimulationResult> rows)
            => rows
                .Select(row => row.Team)
                .DistinctBy(team => team.Id)
                .ToDictionary(team => team.Id, team => FeatureWip.CarriedOverFrom(LeafCapacityFromTheTeam.CapacityOf(UnitId.ForTeam(team.Id), team).FeatureWip));
    }
}
