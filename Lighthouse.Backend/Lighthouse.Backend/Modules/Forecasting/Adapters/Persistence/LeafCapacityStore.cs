using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>Keeps every Team's capacity in its own table, keyed by the Team's id.</summary>
    public sealed class LeafCapacityStore : ILeafCapacityStore
    {
        private const string NotStoredYet = "Team capacities get their table in the slice that copies them from the Team.";

        public Task<IReadOnlyList<LeafCapacityView>> All(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<LeafCapacityView>>([]);

        public Task<LeafCapacityView> ForTeam(UnitId team, CancellationToken cancellationToken)
            => throw new NotImplementedException(NotStoredYet);

        public Task Stage(UnitId team, LeafCapacityValues capacity, CancellationToken cancellationToken)
            => throw new NotImplementedException(NotStoredYet);

        public Task StageForNewTeam(Team team, LeafCapacityValues capacity, CancellationToken cancellationToken)
            => throw new NotImplementedException(NotStoredYet);
    }
}
