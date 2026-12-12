using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class WorkItemRefreshEvents(
        IBlockedItemService blockedItemService,
        ILighthouseClock clock,
        IDomainEventDispatcher domainEventDispatcher)
    {
        public sealed record SyncedItem(WorkItem PersistedItem, bool WasBlockedBeforeSync);

        public bool WasBlocked(Team team, WorkItem? existingItem)
        {
            if (existingItem == null)
            {
                return false;
            }

            return blockedItemService.IsBlocked(existingItem, team);
        }

        public List<IDomainEvent> CollectDomainEvents(Team team, SyncedItem syncedItem, IReadOnlyList<WorkItemStateTransition> newTransitions)
        {
            var workItem = syncedItem.PersistedItem;

            var events = new List<IDomainEvent>();
            events.AddRange(newTransitions.Select(transition => new WorkItemTransitioned(workItem.Id, transition.FromState, transition.ToState)));

            if (!syncedItem.WasBlockedBeforeSync && blockedItemService.IsBlocked(workItem, team))
            {
                events.Add(new WorkItemBlocked(workItem.Id, ResolveBlockReason(workItem)));
            }

            if (syncedItem.WasBlockedBeforeSync && !blockedItemService.IsBlocked(workItem, team))
            {
                events.Add(new WorkItemUnblocked(workItem.Id));
            }

            return events;
        }

        /// <summary>
        /// Staleness is time-driven, so it is derived for everything the team still has rather than for
        /// what this cycle happened to download. An item that stopped changing is
        /// exactly the item a delta cycle stops fetching, and exactly the item that goes stale.
        /// </summary>
        public List<IDomainEvent> CollectStalenessEvents(Team team, List<WorkItem> workItems)
        {
            var events = new List<IDomainEvent>();
            var policy = StalenessPolicy.For(team);

            foreach (var workItem in workItems)
            {
                AddStalenessEventIfThresholdCrossed(team, policy, workItem, events);
            }

            return events;
        }

        private void AddStalenessEventIfThresholdCrossed(Team team, StalenessPolicy policy, WorkItem workItem, List<IDomainEvent> events)
        {
            var verdict = JudgeStaleness(team, policy, workItem);
            var isStaleNow = verdict.IsStale;
            if (isStaleNow && !workItem.WasStaleAtLastSync)
            {
                workItem.WasStaleAtLastSync = true;
                events.Add(new WorkItemBecameStale(workItem.Id, policy.ThresholdCrossedBy(verdict)));
                return;
            }

            if (!isStaleNow)
            {
                workItem.WasStaleAtLastSync = false;
            }
        }

        private static string ResolveBlockReason(WorkItem workItem)
        {
            // The blocked DECISION is owned by IBlockedItemService, which evaluates the rule set; this only
            // supplies human-readable reason text for the WorkItemBlocked event, so the item's current
            // state is the simplest faithful description of "why" without re-deriving the rule match.
            return workItem.State;
        }

        /// <summary>
        /// Judged by the same rule the WIP reads answer with. The cheap checks come first, so an item with
        /// nothing to judge never pays for a blocked evaluation.
        /// </summary>
        private StalenessVerdict JudgeStaleness(Team team, StalenessPolicy policy, WorkItem workItem)
        {
            if (workItem.StateCategory != StateCategories.Doing || !workItem.CurrentStateEnteredAt.HasValue)
            {
                return StalenessVerdict.NotStale;
            }

            var isBlocked = blockedItemService.IsBlocked(workItem, team);
            var candidate = new StalenessCandidate(
                workItem.StateCategory,
                workItem.State,
                workItem.CurrentStateEnteredAt,
                isBlocked,
                isBlocked ? workItem.CurrentStateEnteredAt : null);

            return policy.Evaluate(candidate, clock.Zone, clock.Today);
        }

        public async Task PublishDomainEvents(IReadOnlyList<IDomainEvent> events)
        {
            foreach (var domainEvent in events)
            {
                await PublishDomainEvent(domainEvent);
            }
        }

        private async Task PublishDomainEvent(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case WorkItemTransitioned transitioned:
                    await domainEventDispatcher.PublishAsync(transitioned, CancellationToken.None);
                    break;
                case WorkItemBlocked blocked:
                    await domainEventDispatcher.PublishAsync(blocked, CancellationToken.None);
                    break;
                case WorkItemUnblocked unblocked:
                    await domainEventDispatcher.PublishAsync(unblocked, CancellationToken.None);
                    break;
                case WorkItemBecameStale becameStale:
                    await domainEventDispatcher.PublishAsync(becameStale, CancellationToken.None);
                    break;
            }
        }
    }
}
