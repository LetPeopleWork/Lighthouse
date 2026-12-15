using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>Reads the blocked history of a leaf unit from the blocked spells kept per work item.</summary>
    public class LeafUnitBlockedHistory(
        IWorkItemBlockedTransitionRepository spells,
        IBlockedItemService blockedRule,
        ITeamMetricsService metrics,
        IWorkItemRepository workItems,
        ILighthouseClock clock)
    {
        public bool IsPast(DateOnly day) => day < clock.Today;

        public IReadOnlyList<BlockedItemReading> BlockedItemsAt(Team leafUnit, DateOnly day)
        {
            if (!IsPast(day))
            {
                return
                [
                    .. metrics
                        .GetBlockedEligibleItemsForTeam(leafUnit)
                        .Where(item => blockedRule.IsBlocked(item, leafUnit))
                        .Select(item => new BlockedItemReading(item, true, item.CurrentStateEnteredAt)),
                ];
            }

            var blockedIds = spells.GetBlockedWorkItemIdsAt(day);
            return
            [
                .. workItems
                    .ItemsOfTeam(leafUnit.Id)
                    .Where(item => blockedIds.Contains(item.Id))
                    .Select(item => new BlockedItemReading(item, true, null)),
            ];
        }

        public IReadOnlyList<BlockedItemReading> InProgressAsOf(Team leafUnit, DateTime asOfDate)
        {
            var inProgress = metrics.GetWipSnapshotForTeam(leafUnit, asOfDate).ToList();
            var asOfDay = DateOnly.FromDateTime(asOfDate);

            // For a past day the blocked rule cannot be asked of today's item, because the tags and state it
            // matches on have moved on since. The spells are the record of what was true then, so a past day
            // prefers them. An item with no spell history at all predates capture, and there the rule now is
            // the only answer there is.
            var isPast = IsPast(asOfDay);

            // Indexed once rather than scanned per item: both lookups sit inside the projection below, so a
            // linear scan would make a board of n items cost n squared.
            var openSpellByItem = (isPast ? spells.GetBlockedTransitionsAt(asOfDay) : [])
                .GroupBy(spell => spell.WorkItemId)
                .ToDictionary(group => group.Key, group => group.First());
            var idsWithHistory = (isPast ? spells.GetWorkItemIdsWithBlockedHistory([.. inProgress.Select(item => item.Id)]) : [])
                .ToHashSet();

            return
            [
                .. inProgress.Select(item =>
                {
                    var answerFromHistory = isPast && idsWithHistory.Contains(item.Id);
                    var spell = openSpellByItem.GetValueOrDefault(item.Id);
                    var isBlocked = answerFromHistory ? spell != null : blockedRule.IsBlocked(item, leafUnit);
                    var liveBlockedSince = isBlocked ? item.CurrentStateEnteredAt : (DateTime?)null;
                    var blockedSince = answerFromHistory ? spell?.EnteredAt : liveBlockedSince;
                    return new BlockedItemReading(item, isBlocked, blockedSince);
                }),
            ];
        }
    }
}
