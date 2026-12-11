using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// Reads and stages the capacity of every Team. Staging only adds to the request's unit of work: the save of
    /// the Team commits both together, and a refused save drops the staged capacity with the unit of work.
    /// </summary>
    public interface ILeafCapacityStore
    {
        Task<IReadOnlyList<LeafCapacityView>> All(CancellationToken cancellationToken);

        Task<LeafCapacityView> ForTeam(UnitId team, CancellationToken cancellationToken);

        /// <summary>The same read for a caller that cannot wait, such as a chart that is worked out synchronously.</summary>
        LeafCapacityView ForTeam(UnitId team);

        Task<CapacityStaging> Stage(UnitId team, LeafCapacityValues capacity, CancellationToken cancellationToken);

        /// <summary>Keyed through the Team itself, so the capacity gets the Team's id in the same save that creates the Team.</summary>
        Task<CapacityStaging> StageForNewTeam(Team team, LeafCapacityValues capacity, CancellationToken cancellationToken);

        /// <summary>For a Team stored without going through its settings: the capacity its own columns hold.</summary>
        Task StageForNewTeamFromItsColumns(Team team, CancellationToken cancellationToken);
    }
}
