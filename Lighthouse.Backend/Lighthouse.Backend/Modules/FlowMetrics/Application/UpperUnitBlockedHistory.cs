using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>Reads the blocked history of an upper unit from the blocked spells kept per feature and unit.</summary>
    public class UpperUnitBlockedHistory(
        IFeatureBlockedTransitionRepository spells,
        IBlockedItemService blockedRule,
        IPortfolioMetricsService metrics,
        ILighthouseClock clock)
    {
        public bool IsPast(DateOnly day) => BlockedReadingRule.IsPast(clock, day);

        public IReadOnlyList<BlockedItemReading> BlockedItemsAt(Portfolio upperUnit, DateOnly day)
        {
            if (!IsPast(day))
            {
                return
                [
                    .. metrics
                        .GetBlockedEligibleFeaturesForPortfolio(upperUnit)
                        .Where(feature => blockedRule.IsBlocked(feature, upperUnit))
                        .Select(feature => new BlockedItemReading(feature, true, feature.CurrentStateEnteredAt)),
                ];
            }

            var blockedFeatureIds = spells
                .GetBlockedTransitionsAt(upperUnit.Id, day)
                .Select(spell => spell.FeatureId)
                .ToHashSet();

            // A feature that has left the unit is left out even on days inside its spell.
            return
            [
                .. metrics
                    .GetBlockedEligibleFeaturesForPortfolio(upperUnit)
                    .Where(feature => blockedFeatureIds.Contains(feature.Id))
                    .Select(feature => new BlockedItemReading(feature, true, feature.CurrentStateEnteredAt)),
            ];
        }

        public IReadOnlyList<BlockedItemReading> InProgressAsOf(Portfolio upperUnit, DateTime asOfDate)
        {
            var inProgress = metrics.GetInProgressFeaturesForPortfolio(upperUnit, asOfDate).ToList();
            var asOfDay = DateOnly.FromDateTime(asOfDate);
            var isPast = IsPast(asOfDay);

            // Indexed once rather than scanned per feature, so a unit of n features does not cost n squared.
            var spellStartByFeature = (isPast ? spells.GetBlockedTransitionsAt(upperUnit.Id, asOfDay) : [])
                .GroupBy(spell => spell.FeatureId)
                .ToDictionary(group => group.Key, group => group.First().EnteredAt);
            var idsWithHistory = (isPast ? spells.GetFeatureIdsWithBlockedHistory(upperUnit.Id, [.. inProgress.Select(feature => feature.Id)]) : [])
                .ToHashSet();
            var rule = new BlockedReadingRule(isPast, spellStartByFeature, idsWithHistory);

            // The open spell supplies the blocked-since of a feature that is blocked now.
            var openSpells = spells.GetOpenSpellsForPortfolio(upperUnit.Id);

            return
            [
                .. inProgress.Select(feature => rule.Read(
                    feature,
                    () => blockedRule.IsBlocked(feature, upperUnit),
                    _ => openSpells.TryGetValue(feature.Id, out var openSpell) ? openSpell.EnteredAt : (DateTime?)null)),
            ];
        }
    }
}
