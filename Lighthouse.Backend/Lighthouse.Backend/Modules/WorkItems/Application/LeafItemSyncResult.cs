using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>What the transition writer and the event policy each need of one Work Item this cycle synced.</summary>
    internal sealed record LeafItemSyncResult(WorkItemTransitionWriter.WorkItemWithTransitions WithTransitions, WorkItemRefreshEvents.SyncedItem Synced)
    {
        public WorkItem PersistedItem => Synced.PersistedItem;
    }
}
