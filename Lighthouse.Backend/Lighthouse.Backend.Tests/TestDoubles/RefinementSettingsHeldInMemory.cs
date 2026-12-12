using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Refinement.Application;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>Refinement settings kept per Team id in memory, for tests that build the Refinement services without a database.</summary>
    public sealed class RefinementSettingsHeldInMemory : IRefinementSettingsStore
    {
        private readonly Dictionary<int, RefinementSettings> held = [];

        public RefinementSettingsHeldInMemory Keep(int teamId, RefinementSettings settings)
        {
            held[teamId] = settings;
            return this;
        }

        public RefinementSettings? Of(int teamId) => held.GetValueOrDefault(teamId);

        public bool HasRefinementStates(int teamId) => Of(teamId) is { States.Count: > 0 };

        public IReadOnlySet<int> TeamsWithRefinementStates() => held.Keys.Where(HasRefinementStates).ToHashSet();

        public void Stage(Team team, RefinementSettings settings) => Keep(team.Id, settings);
    }
}
