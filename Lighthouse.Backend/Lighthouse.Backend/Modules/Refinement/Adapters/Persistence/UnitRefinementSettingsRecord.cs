using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.Modules.Refinement.Adapters.Persistence
{
    /// <summary>The refinement settings one Team keeps, owned by Refinement and keyed by the Team's id.</summary>
    public sealed class UnitRefinementSettingsRecord
    {
        private UnitRefinementSettingsRecord()
        {
        }

        public int TeamId { get; private set; }

        public RefinementSettings? Settings { get; private set; }

        /// <summary>Only set for a Team saved together with its settings, so that save gives the record the Team's id.</summary>
        public Team? Team { get; private set; }

        public static UnitRefinementSettingsRecord For(int teamId, RefinementSettings settings) => new() { TeamId = teamId, Settings = settings };

        public static UnitRefinementSettingsRecord ForNewTeam(Team team, RefinementSettings settings) => new() { Team = team, Settings = settings };

        public void Take(RefinementSettings settings) => Settings = settings;
    }
}
