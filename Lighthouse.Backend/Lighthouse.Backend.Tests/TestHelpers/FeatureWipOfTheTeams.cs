using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A plan built straight from rows takes each Team's Feature WIP as the forecast reads it from the Team's leaf
    /// capacity; these fixtures keep that value on the Team, so this reads it from there for every Team of the rows.
    /// </summary>
    public static class FeatureWipOfTheTeams
    {
        public static IReadOnlyDictionary<int, FeatureWip> In(IEnumerable<SimulationResult> rows)
            => rows
                .Select(row => row.Team)
                .DistinctBy(team => team.Id)
                .ToDictionary(team => team.Id, team => FeatureWip.CarriedOverFrom(team.FeatureWIP));
    }
}
