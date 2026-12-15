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
        public bool IsPast(DateOnly day) => day < clock.Today;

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

            // For a past day the blocked rule cannot be asked of today's feature, because the state it matches
            // on has moved on since. The captured spells are the record of what was true then. A feature with
            // no spell history at all predates capture, and there the rule now is the only answer; a feature
            // with history but no spell that day was not blocked, because the absence of a spell is evidence.
            var isPast = IsPast(asOfDay);

            // Indexed once rather than scanned per feature: both lookups sit inside the projection below, so a
            // linear scan would make a unit of n features cost n squared.
            var openSpellByFeature = (isPast ? spells.GetBlockedTransitionsAt(upperUnit.Id, asOfDay) : [])
                .GroupBy(spell => spell.FeatureId)
                .ToDictionary(group => group.Key, group => group.First());
            var idsWithHistory = (isPast ? spells.GetFeatureIdsWithBlockedHistory(upperUnit.Id, [.. inProgress.Select(feature => feature.Id)]) : [])
                .ToHashSet();

            // The open spell supplies the blocked-since of a feature that is blocked now.
            var openSpells = spells.GetOpenSpellsForPortfolio(upperUnit.Id);

            return
            [
                .. inProgress.Select(feature =>
                {
                    var answerFromHistory = isPast && idsWithHistory.Contains(feature.Id);
                    var spell = openSpellByFeature.GetValueOrDefault(feature.Id);
                    var isBlocked = answerFromHistory ? spell != null : blockedRule.IsBlocked(feature, upperUnit);
                    var liveBlockedSince = openSpells.TryGetValue(feature.Id, out var openSpell) ? openSpell.EnteredAt : (DateTime?)null;
                    return new BlockedItemReading(feature, isBlocked, answerFromHistory ? spell?.EnteredAt : liveBlockedSince);
                }),
            ];
        }
    }
}
