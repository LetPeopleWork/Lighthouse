using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>The one rule that says whether a unit refreshes or is skipped.</summary>
    public static class UnitRefreshEligibility
    {
        private const int TeamsOfTheFreeTier = 3;

        private const int PortfoliosOfTheFreeTier = 1;

        /// <summary>
        /// A unit that reads no item types is skipped, because a query narrowed by none finds nothing and the refresh
        /// would remove everything the unit holds. Without Premium, a level holding more units than the free tier
        /// allows is skipped as a whole.
        /// </summary>
        public static RefreshEligibility For(UnitView unit, LevelRole role, bool premium, int unitCountOnLevel, bool needsItemTypes = false)
        {
            ArgumentNullException.ThrowIfNull(unit);

            if (needsItemTypes)
            {
                return new RefreshEligibility.Skip(SkipReason.NeedsItemTypes);
            }

            if (!premium && unitCountOnLevel > FreeTierLimitOf(role))
            {
                return new RefreshEligibility.Skip(SkipReason.FreeTierExceeded);
            }

            return new RefreshEligibility.Refresh();
        }

        private static int FreeTierLimitOf(LevelRole role) => role switch
        {
            LevelRole.Leaf => TeamsOfTheFreeTier,
            LevelRole.FeatureLevel => PortfoliosOfTheFreeTier,
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "A level is either the leaf or the Feature level."),
        };
    }
}
