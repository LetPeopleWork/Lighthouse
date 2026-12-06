using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <remarks>
    /// Counts what the scope's context tracks, not the stored rows: a removal still waiting for its save is held, and one
    /// already saved is no longer tracked.
    /// </remarks>
    public sealed class TrackedWorkItemCount(LighthouseAppContext context) : ITrackedWorkItemCount
    {
        public int OfTeam(int teamId) => context.ChangeTracker.Entries<WorkItem>().Count(entry => entry.Entity.TeamId == teamId);
    }
}
