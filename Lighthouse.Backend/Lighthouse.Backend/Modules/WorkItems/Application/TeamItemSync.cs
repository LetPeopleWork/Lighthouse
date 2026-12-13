using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class TeamItemSync(
        ILogger<TeamItemSync> logger,
        ILighthouseClock clock,
        IWorkItemRepository workItemRepository,
        TeamItemDownload teamItemDownload,
        WorkItemTransitionWriter transitionWriter,
        WorkItemRefreshEvents refreshEvents)
    {
        public async Task<SyncOutcome> RefreshWorkItems(TeamOnItsConnection team, bool fetchShapeChanged)
        {
            // Stryker disable once all: one of three copies of an announcement the operator only ever sees once; the scenario counts it by level, not by wording.
            logger.LogDebug("Updating Work Items for Team {TeamName}", team.Team.Name);

            var syncTime = clock.Now.UtcDateTime;
            var connector = teamItemDownload.ConnectorFor(team);

            List<WorkItem> storedWorkItems = [.. workItemRepository.ItemsOfTeam(team.Team.Id)];

            var fetch = await teamItemDownload.ResolveRemoteFetch(connector, team, storedWorkItems, fetchShapeChanged);

            var itemsWithTransitions = SyncDownloadedItems(connector, team, storedWorkItems, fetch.WorkItems, syncTime);
            var itemsRemovedThisCycle = RemoveItemsThatLeftTheQuery(storedWorkItems, fetch.StillOnTheTracker);

            await workItemRepository.Save();

            var events = new List<IDomainEvent>();
            foreach (var syncedItem in itemsWithTransitions)
            {
                var newTransitions = transitionWriter.SyncStateTransitions(syncedItem.WithTransitions);
                events.AddRange(refreshEvents.CollectDomainEvents(team.Team, syncedItem.Synced, newTransitions));
            }

            events.AddRange(refreshEvents.CollectStalenessEvents(team.Team, EverythingTheTeamStillHas(storedWorkItems, itemsWithTransitions, itemsRemovedThisCycle)));

            await transitionWriter.Save();
            await workItemRepository.Save();

            WarnOnceAboutItemsAnotherLeafUnitReads(team);

            await refreshEvents.PublishDomainEvents(events);

            return fetch.Outcome;
        }

        /// <summary>
        /// Downloaded payloads only. SyncWorkItem writes the item and WithSyncDeltaTransition dates a move at
        /// this sync, so an item whose remote stamp did not move must never reach this loop.
        /// </summary>
        private List<LeafItemSyncResult> SyncDownloadedItems(IWorkTrackingConnector connector, TeamOnItsConnection team, List<WorkItem> storedWorkItems, List<WorkItem> downloaded, DateTime syncTime)
        {
            var itemsWithTransitions = new List<LeafItemSyncResult>();

            foreach (var item in downloaded)
            {
                var existingItem = storedWorkItems.SingleOrDefault(wi => wi.ReferenceId == item.ReferenceId);
                var priorState = existingItem?.State;
                var wasBlocked = refreshEvents.WasBlocked(team.Team, existingItem);
                var persistedItem = SyncWorkItem(item, existingItem);

                var syncedTransitions = WorkItemTransitionWriter.WithSyncDeltaTransition(connector, team.Connection, persistedItem, item.SyncedTransitions, priorState, syncTime);
                itemsWithTransitions.Add(new LeafItemSyncResult(
                    new WorkItemTransitionWriter.WorkItemWithTransitions(persistedItem, syncedTransitions, item.TransitionsAreItsWholeHistory),
                    new WorkItemRefreshEvents.SyncedItem(persistedItem, wasBlocked)));
            }

            return itemsWithTransitions;
        }

        /// <summary>Removal is a set difference against the whole query, never against what was downloaded.</summary>
        private List<WorkItem> RemoveItemsThatLeftTheQuery(List<WorkItem> storedWorkItems, HashSet<string> stillOnTheTracker)
        {
            var itemsRemovedThisCycle = storedWorkItems.FindAll(stored => !stillOnTheTracker.Contains(stored.ReferenceId));

            foreach (var itemToRemove in itemsRemovedThisCycle)
            {
                workItemRepository.Remove(itemToRemove.Id);
                logger.LogDebug("Removed Work Item {WorkItemId}", itemToRemove.ReferenceId);
            }

            return itemsRemovedThisCycle;
        }

        /// <summary>
        /// Everything stored for the team as this cycle leaves it: what was already there, minus what the
        /// tracker no longer returns - raising staleness for a just-deleted item would name a dead id -
        /// plus whatever this cycle added.
        /// </summary>
        private static List<WorkItem> EverythingTheTeamStillHas(List<WorkItem> storedWorkItems, List<LeafItemSyncResult> syncedItems, List<WorkItem> itemsRemovedThisCycle)
        {
            var survivors = storedWorkItems.FindAll(stored => !itemsRemovedThisCycle.Contains(stored));
            survivors.AddRange(syncedItems
                .ConvertAll(syncedItem => syncedItem.PersistedItem)
                .FindAll(persistedItem => !survivors.Contains(persistedItem)));

            return survivors;
        }

        private void WarnOnceAboutItemsAnotherLeafUnitReads(TeamOnItsConnection leafUnit)
        {
            var shared = workItemRepository.CountItemsOfLeafUnitAlsoReadByAnother(leafUnit.Team.Id);
            if (shared > 0)
            {
                logger.LogWarning("{SharedCount} Work Items of {LeafUnitName} are also read by another leaf unit; each counts for both", shared, leafUnit.Team.Name);
            }
        }

        private WorkItem SyncWorkItem(WorkItem item, WorkItem? existingItem)
        {
            if (existingItem == null)
            {
                workItemRepository.Add(item);
                logger.LogDebug("Added Work Item {WorkItemId}", item.ReferenceId);
                return item;
            }

            existingItem.Update(item);
            workItemRepository.Update(existingItem);
            logger.LogDebug("Updated Work Item {WorkItemId}", item.ReferenceId);
            return existingItem;
        }
    }
}
