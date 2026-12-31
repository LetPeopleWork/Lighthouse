using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class LeafItemSync(
        ILogger<LeafItemSync> logger,
        ILighthouseClock clock,
        IWorkItemRepository workItemRepository,
        LeafItemDownload leafItemDownload,
        WorkItemTransitionWriter transitionWriter,
        WorkItemRefreshEvents refreshEvents)
    {
        public async Task<SyncOutcome> RefreshWorkItems(TeamOnItsConnection team, bool fetchShapeChanged)
        {
            // Stryker disable once all: one of three copies of an announcement the operator only ever sees once; the scenario counts it by level, not by wording.
            logger.LogDebug("Updating Work Items for Team {TeamName}", team.Team.Name);

            var syncTime = clock.Now.UtcDateTime;
            var connector = leafItemDownload.ConnectorFor(team);

            List<WorkItem> storedWorkItems = [.. workItemRepository.ItemsOfTeam(team.Team.Id)];

            var fetch = await leafItemDownload.ResolveRemoteFetch(connector, team, storedWorkItems, fetchShapeChanged);

            var itemsWithTransitions = SyncDownloadedItems(connector, team, storedWorkItems, fetch.WorkItems, syncTime);
            var itemsRemovedThisCycle = RemoveItemsThatLeftTheQuery(storedWorkItems, fetch.StillOnTheTracker);

            await workItemRepository.Save();

            var events = new List<IDomainEvent>();
            foreach (var syncedItem in itemsWithTransitions)
            {
                events.AddRange(transitionWriter.SyncStateTransitions(syncedItem)
                    .Select(transition => new WorkItemTransitioned(syncedItem.PersistedItem.Id, transition.FromState, transition.ToState)));
            }

            var itemsStillHeld = EverythingTheTeamStillHas(storedWorkItems, itemsWithTransitions, itemsRemovedThisCycle);
            events.AddRange(refreshEvents.CollectBlockedEvents(team.Team, itemsStillHeld));

            await transitionWriter.Save();
            await workItemRepository.Save();

            WarnAboutItemsAnotherLeafUnitReads(team);

            await refreshEvents.PublishDomainEvents(events);

            // Publishing opened and closed the blocked spells, and a blocked item is stale by the age of its spell.
            // It marks the item as announced; the save at the end of the refresh keeps that mark.
            var stalenessEvents = refreshEvents.CollectStalenessEvents(team.Team, itemsStillHeld);
            await refreshEvents.PublishDomainEvents(stalenessEvents);

            return fetch.Outcome;
        }

        /// <summary>
        /// Downloaded payloads only. SyncWorkItem writes the item and WithSyncDeltaTransition dates a move at
        /// this sync, so an item whose remote stamp did not move must never reach this loop.
        /// </summary>
        private List<WorkItemTransitionWriter.WorkItemWithTransitions> SyncDownloadedItems(IWorkTrackingConnector connector, TeamOnItsConnection team, List<WorkItem> storedWorkItems, List<WorkItem> downloaded, DateTime syncTime)
        {
            var itemsWithTransitions = new List<WorkItemTransitionWriter.WorkItemWithTransitions>();

            foreach (var item in downloaded)
            {
                var existingItem = storedWorkItems.SingleOrDefault(wi => wi.ReferenceId == item.ReferenceId);
                var priorState = existingItem?.State;
                var persistedItem = SyncWorkItem(item, existingItem);

                var syncedTransitions = WorkItemTransitionWriter.WithSyncDeltaTransition(connector, team.Connection, persistedItem, item.SyncedTransitions, priorState, syncTime);
                itemsWithTransitions.Add(new WorkItemTransitionWriter.WorkItemWithTransitions(persistedItem, syncedTransitions, item.TransitionsAreItsWholeHistory));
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
        private static List<WorkItem> EverythingTheTeamStillHas(List<WorkItem> storedWorkItems, List<WorkItemTransitionWriter.WorkItemWithTransitions> syncedItems, List<WorkItem> itemsRemovedThisCycle)
        {
            var survivors = storedWorkItems.FindAll(stored => !itemsRemovedThisCycle.Contains(stored));
            survivors.AddRange(syncedItems
                .ConvertAll(syncedItem => syncedItem.PersistedItem)
                .FindAll(persistedItem => !survivors.Contains(persistedItem)));

            return survivors;
        }

        private void WarnAboutItemsAnotherLeafUnitReads(TeamOnItsConnection leafUnit)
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
