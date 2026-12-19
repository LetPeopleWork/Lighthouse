using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>The one rule that says whether a unit refreshes or is skipped.</summary>
    public static class UnitRefreshEligibility
    {
        /// <summary>
        /// A unit that reads no item types is skipped, because a query narrowed by none finds nothing and the refresh
        /// would remove everything the unit holds. Without Premium, a unit is skipped when its level, by its position and
        /// the count of its own units, is outside the free tier.
        /// </summary>
        public static RefreshEligibility For(UnitView unit, LevelPosition position, bool premium, int unitCountOnLevel, bool needsItemTypes = false)
        {
            ArgumentNullException.ThrowIfNull(unit);

            if (needsItemTypes)
            {
                return new RefreshEligibility.Skip(SkipReason.NeedsItemTypes);
            }

            if (!premium && !DefaultFreeTierLimit.Allows(position, unitCountOnLevel))
            {
                return new RefreshEligibility.Skip(SkipReason.FreeTierExceeded);
            }

            return new RefreshEligibility.Refresh();
        }
    }
}
