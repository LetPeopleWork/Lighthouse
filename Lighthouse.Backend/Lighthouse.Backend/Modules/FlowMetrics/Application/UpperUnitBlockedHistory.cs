using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>Reads the blocked history of an upper unit from the blocked spells kept per feature and unit.</summary>
    public class UpperUnitBlockedHistory(
        IFeatureBlockedTransitionRepository spells,
        IBlockedItemService blockedRule,
        IUpperUnitItems upperUnitItems,
        ILighthouseClock clock)
    {
        public bool IsPast(DateOnly day) => BlockedReadingRule.IsPast(clock, day);

        // A feature that has left the unit is left out even on days inside its spell.
        public IReadOnlyList<BlockedItemReading> BlockedItemsAt(Portfolio upperUnit, DateOnly day)
            => RuleOn(upperUnit, day).BlockedAmong(
                upperUnitItems.ToDoOrInProgress(upperUnit),
                feature => blockedRule.IsBlocked(feature, upperUnit));

        public IReadOnlyList<BlockedItemReading> InProgressAsOf(Portfolio upperUnit, DateTime asOfDate)
        {
            var inProgress = upperUnitItems.InProgressOn(upperUnit, asOfDate).ToList();
            var asOfDay = DateOnly.FromDateTime(asOfDate);
            var idsWithHistory = (IsPast(asOfDay) ? spells.GetFeatureIdsWithBlockedHistory(upperUnit.Id, [.. inProgress.Select(feature => feature.Id)]) : [])
                .ToHashSet();

            return RuleOn(upperUnit, asOfDay).EachOf(inProgress, idsWithHistory, feature => blockedRule.IsBlocked(feature, upperUnit));
        }

        private BlockedReadingRule RuleOn(Portfolio upperUnit, DateOnly day)
        {
            var isPast = IsPast(day);
            IEnumerable<FeatureBlockedTransition> openThatDay = isPast ? spells.GetBlockedTransitionsAt(upperUnit.Id, day) : spells.GetOpenSpellsForPortfolio(upperUnit.Id).Values;

            return new BlockedReadingRule(isPast, openThatDay.Select(spell => (spell.FeatureId, spell.EnteredAt)));
        }
    }
}
