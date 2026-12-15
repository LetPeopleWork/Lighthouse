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
        public bool IsPast(DateOnly day) => BlockedReadingRule.IsPast(clock, day);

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
            var isPast = IsPast(asOfDay);

            // Indexed once rather than scanned per item, so a board of n items does not cost n squared.
            var spellStartByItem = (isPast ? spells.GetBlockedTransitionsAt(asOfDay) : [])
                .GroupBy(spell => spell.WorkItemId)
                .ToDictionary(group => group.Key, group => group.First().EnteredAt);
            var idsWithHistory = (isPast ? spells.GetWorkItemIdsWithBlockedHistory([.. inProgress.Select(item => item.Id)]) : [])
                .ToHashSet();
            var rule = new BlockedReadingRule(isPast, spellStartByItem, idsWithHistory);

            return
            [
                .. inProgress.Select(item => rule.Read(
                    item,
                    () => blockedRule.IsBlocked(item, leafUnit),
                    isBlocked => isBlocked ? item.CurrentStateEnteredAt : null)),
            ];
        }
    }
}
