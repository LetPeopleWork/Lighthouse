using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers every Team's capacity with the values of its own columns, as the upgrade copies them, and keeps what is
    /// staged so a test can read it back. A Team it cannot find holds today's defaults, and a capacity staged for a Team is what it then answers.
    /// </summary>
    public sealed class LeafCapacityFromTheTeam(Func<int, Task<Team?>> teamOf) : ILeafCapacityStore
    {
        public static LeafCapacityFromTheTeam OfNoTeam => new(_ => Task.FromResult<Team?>(null));

        /// <summary>Reads the Teams when asked, so a fixture may add a Team after it has built the forecast.</summary>
        public static LeafCapacityFromTheTeam OfTheTeams(IReadOnlyDictionary<int, Team> teams) => new(id => Task.FromResult(teams.GetValueOrDefault(id)));

        public List<(UnitId Team, LeafCapacityValues Capacity)> Staged { get; } = [];

        public Task<IReadOnlyList<LeafCapacityView>> All(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<LeafCapacityView>>([]);

        public async Task<LeafCapacityView> ForTeam(UnitId team, CancellationToken cancellationToken)
            => Staged.Count > 0 && Staged.LastOrDefault(staged => staged.Team == team) is { Capacity: not null } latest
                ? new LeafCapacityView(team, latest.Capacity.FeatureWip, latest.Capacity.UseFixedDatesForThroughput, latest.Capacity.ThroughputHistoryDays,
                    latest.Capacity.ThroughputHistoryStartDate, latest.Capacity.ThroughputHistoryEndDate, latest.Capacity.ForecastFilterRuleSetJson)
                : await teamOf(team.Number) is { } stored
                ? CapacityOf(team, stored)
                : new LeafCapacityView(team, 0, false, Team.DefaultThroughputHistoryDays, null, null, null);

        public LeafCapacityView ForTeam(UnitId team) => ForTeam(team, CancellationToken.None).GetAwaiter().GetResult();

        /// <summary>The capacity the upgrade copies from the Team's own columns.</summary>
        public static LeafCapacityView CapacityOf(UnitId team, Team stored)
            => new(team, stored.FeatureWIP, stored.UseFixedDatesForThroughput, stored.ThroughputHistory,
                stored.ThroughputHistoryStartDate, stored.ThroughputHistoryEndDate, stored.ForecastFilterRuleSetJson);

        public Task<CapacityStaging> Stage(UnitId team, LeafCapacityValues capacity, CancellationToken cancellationToken)
        {
            Staged.Add((team, capacity));
            return Task.FromResult<CapacityStaging>(new CapacityStaging.Staged());
        }

        public Task StageForNewTeamFromItsColumns(Team team, CancellationToken cancellationToken)
        {
            Staged.Add((UnitId.ForTeam(team.Id), new LeafCapacityValues(team.FeatureWIP, team.UseFixedDatesForThroughput, team.ThroughputHistory, team.ThroughputHistoryStartDate, team.ThroughputHistoryEndDate, team.ForecastFilterRuleSetJson)));
            return Task.CompletedTask;
        }

        public Task<CapacityStaging> StageForNewTeam(Team team, LeafCapacityValues capacity, CancellationToken cancellationToken)
        {
            Staged.Add((UnitId.ForTeam(team.Id), capacity));
            return Task.FromResult<CapacityStaging>(new CapacityStaging.Staged());
        }
    }
}
