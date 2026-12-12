using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    /// <summary>The refinement settings of every Team, which Refinement keeps apart from the Team itself.</summary>
    public interface IRefinementSettingsStore
    {
        /// <summary>Null until a Team admin first saves the refinement section, or when there is no such Team.</summary>
        RefinementSettings? Of(int teamId);

        /// <summary>Whether the Team has chosen at least one state to refine in.</summary>
        bool HasRefinementStates(int teamId);

        /// <summary>The ids of every Team that has chosen at least one state to refine in, in one read.</summary>
        IReadOnlySet<int> TeamsWithRefinementStates();

        /// <summary>
        /// Keeps the settings for the Team in the caller's unit of work, so they are stored with the Team's own save.
        /// A Team not stored yet gets them through that save, together with its id.
        /// </summary>
        void Stage(Team team, RefinementSettings settings);
    }
}
