using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class WorkItemRefreshEvents(
        IBlockedItemService blockedItemService,
        IWorkItemBlockedTransitionRepository blockedSpells,
        ILighthouseClock clock,
        IDomainEventDispatcher domainEventDispatcher)
    {
        /// <summary>The blocked spells to open and close, judged for everything the unit still has once the items are stored.</summary>
        public List<IDomainEvent> CollectBlockedEvents(Team leafUnit, List<WorkItem> workItems)
        {
            var changes = BlockedSpellChanges<WorkItem>.Of(workItems, item => blockedItemService.IsBlocked(item, leafUnit), blockedSpells.GetOpenSpellsOfLeafUnit(leafUnit.Id).Keys);

            return
            [
                .. changes.ToOpen.Select(item => new WorkItemBlocked(item.Id, ResolveBlockReason(item))),
                .. changes.ToClose.Select(item => new WorkItemUnblocked(item.Id)),
            ];
        }

        /// <summary>
        /// Staleness is time-driven, so it is derived for everything the team still has rather than for
        /// what this cycle happened to download. An item that stopped changing is
        /// exactly the item a delta cycle stops fetching, and exactly the item that goes stale. A blocked item is counted
        /// from its open spell, so this is asked only after the blocked events of the cycle were published.
        /// </summary>
        public List<IDomainEvent> CollectStalenessEvents(Team team, List<WorkItem> workItems)
        {
            var events = new List<IDomainEvent>();
            var policy = StalenessPolicy.For(team);
            var openSpells = blockedSpells.GetOpenSpellsOfLeafUnit(team.Id);

            foreach (var workItem in workItems)
            {
                AddStalenessEventIfThresholdCrossed(team, policy, workItem, openSpells.GetValueOrDefault(workItem.Id)?.EnteredAt, events);
            }

            return events;
        }

        public async Task PublishDomainEvents(IReadOnlyList<IDomainEvent> events)
        {
            foreach (var domainEvent in events)
            {
                await PublishDomainEvent(domainEvent);
            }
        }

        private void AddStalenessEventIfThresholdCrossed(Team team, StalenessPolicy policy, WorkItem workItem, DateTime? spellStart, List<IDomainEvent> events)
        {
            var verdict = JudgeStaleness(team, policy, workItem, spellStart);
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
        private StalenessVerdict JudgeStaleness(Team team, StalenessPolicy policy, WorkItem workItem, DateTime? spellStart)
        {
            if (workItem.StateCategory != StateCategories.Doing || (workItem.CurrentStateEnteredAt is null && spellStart is null))
            {
                return StalenessVerdict.NotStale;
            }

            var isBlocked = blockedItemService.IsBlocked(workItem, team);
            var candidate = new StalenessCandidate(
                workItem.StateCategory,
                workItem.State,
                workItem.CurrentStateEnteredAt,
                isBlocked,
                isBlocked ? spellStart : null);

            return policy.Evaluate(candidate, clock.Zone, clock.Today);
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
