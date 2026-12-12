using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>Keeps every Team's capacity in its own table, keyed by the Team's id.</summary>
    public sealed class LeafCapacityStore(LighthouseAppContext context) : ILeafCapacityStore
    {
        public async Task<IReadOnlyList<LeafCapacityView>> All(CancellationToken cancellationToken)
        {
            var held = await context.LeafCapacities.AsNoTracking().OrderBy(capacity => capacity.TeamId).ToListAsync(cancellationToken);
            return [.. held.Select(ViewOf)];
        }

        /// <remarks>
        /// A Team stored without going through the Team settings (an import, or a Team from before its record
        /// existed) has no record until its settings are next saved, so until then its own columns are its capacity.
        /// </remarks>
        public async Task<LeafCapacityView> ForTeam(UnitId team, CancellationToken cancellationToken)
        {
            var held = await HeldBy(team).SingleOrDefaultAsync(cancellationToken);
            return Answer(team, held, held is null ? await StoredAs(team).SingleOrDefaultAsync(cancellationToken) : null);
        }

        public LeafCapacityView ForTeam(UnitId team)
        {
            var held = HeldBy(team).SingleOrDefault();
            return Answer(team, held, held is null ? StoredAs(team).SingleOrDefault() : null);
        }

        private static LeafCapacityView Answer(UnitId team, LeafCapacity? held, Team? stored)
            => held is not null ? ViewOf(held) : CopiedFrom(team, stored);

        private IQueryable<LeafCapacity> HeldBy(UnitId team)
            => context.LeafCapacities.AsNoTracking().Where(capacity => capacity.TeamId == team.Number);

        private IQueryable<Team> StoredAs(UnitId team)
            => context.Teams.AsNoTracking().Where(candidate => candidate.Id == team.Number);

        private static LeafCapacityView CopiedFrom(UnitId team, Team? stored)
            => stored is not null
                ? ViewOf(LeafCapacity.CopiedFrom(stored))
                : throw new InvalidOperationException(
                    $"No capacity can be read for {team}: no Team {team.Number} is stored. Read the capacity of a Team that exists; the Teams list (GET /api/latest/teams) names them.");

        public async Task<CapacityStaging> Stage(UnitId team, LeafCapacityValues capacity, CancellationToken cancellationToken)
            => FeatureWip.Requested(capacity.FeatureWip) switch
            {
                FeatureWipRequest.Accepted accepted => await StageFor(team, accepted.FeatureWip, capacity, cancellationToken),
                FeatureWipRequest.Refused refused => new CapacityStaging.FeatureWipRefused(refused.Reason, FeatureWip.Least),
                _ => throw UnknownAnswerTo(capacity),
            };

        public Task<CapacityStaging> StageForNewTeam(Team team, LeafCapacityValues capacity, CancellationToken cancellationToken)
            => Task.FromResult<CapacityStaging>(FeatureWip.Requested(capacity.FeatureWip) switch
            {
                FeatureWipRequest.Accepted accepted => StageForNewTeam(team, accepted.FeatureWip, capacity),
                FeatureWipRequest.Refused refused => new CapacityStaging.FeatureWipRefused(refused.Reason, FeatureWip.Least),
                _ => throw UnknownAnswerTo(capacity),
            });

        public Task StageForNewTeamFromItsColumns(Team team, CancellationToken cancellationToken)
        {
            context.LeafCapacities.Add(LeafCapacity.CopiedForNewTeam(team));
            return Task.CompletedTask;
        }

        private async Task<CapacityStaging> StageFor(UnitId team, FeatureWip featureWip, LeafCapacityValues capacity, CancellationToken cancellationToken)
        {
            if (await TrackedHeldBy(team, cancellationToken) is { } held)
            {
                held.Take(featureWip, capacity.UseFixedDatesForThroughput, capacity.ThroughputHistoryDays,
                    capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson);
                return new CapacityStaging.Staged();
            }

            context.LeafCapacities.Add(LeafCapacity.Create(team.Number, featureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson));
            return new CapacityStaging.Staged();
        }

        // A capacity staged earlier in this save is only in the change tracker, so it is looked for there first.
        private async Task<LeafCapacity?> TrackedHeldBy(UnitId team, CancellationToken cancellationToken)
            => context.LeafCapacities.Local.SingleOrDefault(capacity => capacity.TeamId == team.Number)
                ?? await context.LeafCapacities.SingleOrDefaultAsync(capacity => capacity.TeamId == team.Number, cancellationToken);

        private CapacityStaging.Staged StageForNewTeam(Team team, FeatureWip featureWip, LeafCapacityValues capacity)
        {
            context.LeafCapacities.Add(LeafCapacity.CreateForNewTeam(team, featureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson));
            return new CapacityStaging.Staged();
        }

        // FeatureWipRequest has only the two answers above; a third would be a programming error in Forecasting's domain.
        private static InvalidOperationException UnknownAnswerTo(LeafCapacityValues capacity)
            => new($"Asking for a Feature WIP of {capacity.FeatureWip} gave an answer that is neither accepted nor refused. Handle the new answer of FeatureWip.Requested here.");

        private static LeafCapacityView ViewOf(LeafCapacity capacity)
            => new(UnitId.ForTeam(capacity.TeamId), capacity.FeatureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson);
    }
}
