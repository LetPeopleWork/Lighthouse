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
        ILeafUnitItems leafUnitItems,
        IWorkItemRepository workItems,
        ILighthouseClock clock)
    {
        public bool IsPast(DateOnly day) => BlockedReadingRule.IsPast(clock, day);

        // A past day lists every item of the unit that was blocked then, also one finished since.
        public IReadOnlyList<BlockedItemReading> BlockedItemsAt(Team leafUnit, DateOnly day)
            => RuleOn(leafUnit, day).BlockedAmong(
                IsPast(day) ? workItems.ItemsOfTeam(leafUnit.Id) : leafUnitItems.ToDoOrInProgress(leafUnit),
                item => blockedRule.IsBlocked(item, leafUnit));

        public IReadOnlyList<BlockedItemReading> InProgressAsOf(Team leafUnit, DateTime asOfDate)
        {
            var inProgress = leafUnitItems.InProgressOn(leafUnit, asOfDate).ToList();
            var asOfDay = DateOnly.FromDateTime(asOfDate);
            var idsWithHistory = (IsPast(asOfDay) ? spells.GetWorkItemIdsWithBlockedHistory([.. inProgress.Select(item => item.Id)]) : [])
                .ToHashSet();

            return RuleOn(leafUnit, asOfDay).EachOf(inProgress, idsWithHistory, item => blockedRule.IsBlocked(item, leafUnit));
        }

        private BlockedReadingRule RuleOn(Team leafUnit, DateOnly day)
        {
            var isPast = IsPast(day);
            IEnumerable<WorkItemBlockedTransition> openThatDay = isPast ? spells.GetBlockedTransitionsAt(day) : spells.GetOpenSpellsOfLeafUnit(leafUnit.Id).Values;

            return new BlockedReadingRule(isPast, openThatDay.Select(spell => (spell.WorkItemId, spell.EnteredAt)));
        }
    }
}
