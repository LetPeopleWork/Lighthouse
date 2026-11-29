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
        /// A Team stored without going through the Team settings (demo data, an import) has no record until the next
        /// start copies it, so until then its own columns are its capacity.
        /// </remarks>
        public async Task<LeafCapacityView> ForTeam(UnitId team, CancellationToken cancellationToken)
        {
            if (await context.LeafCapacities.AsNoTracking().SingleOrDefaultAsync(capacity => capacity.TeamId == team.Number, cancellationToken) is { } held)
            {
                return ViewOf(held);
            }

            var stored = await context.Teams.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == team.Number, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"No capacity can be read for {team}: no Team {team.Number} is stored. Read the capacity of a Team that exists; the Teams list (GET /api/latest/teams) names them.");

            return ViewOf(LeafCapacity.CopiedFrom(stored));
        }

        public async Task<CapacityStaging> Stage(UnitId team, LeafCapacityValues capacity, CancellationToken cancellationToken)
        {
            if (await context.LeafCapacities.FindAsync([team.Number], cancellationToken) is { } held)
            {
                held.Take(capacity.FeatureWip, capacity.AutomaticallyAdjustFeatureWip, capacity.UseFixedDatesForThroughput, capacity.ThroughputHistoryDays,
                    capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson);
                return new CapacityStaging.Staged();
            }

            context.LeafCapacities.Add(LeafCapacity.Create(team.Number, capacity.FeatureWip, capacity.AutomaticallyAdjustFeatureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson));
            return new CapacityStaging.Staged();
        }

        public Task<CapacityStaging> StageForNewTeam(Team team, LeafCapacityValues capacity, CancellationToken cancellationToken)
        {
            context.LeafCapacities.Add(LeafCapacity.CreateForNewTeam(team, capacity.FeatureWip, capacity.AutomaticallyAdjustFeatureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson));
            return Task.FromResult<CapacityStaging>(new CapacityStaging.Staged());
        }

        private static LeafCapacityView ViewOf(LeafCapacity capacity)
            => new(UnitId.ForTeam(capacity.TeamId), capacity.FeatureWip, capacity.AutomaticallyAdjustFeatureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson);
    }
}
