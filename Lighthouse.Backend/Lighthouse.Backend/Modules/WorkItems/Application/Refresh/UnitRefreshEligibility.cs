using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>The one rule that says whether a unit refreshes or is skipped.</summary>
    public static class UnitRefreshEligibility
    {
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

            if (!premium && unitCountOnLevel > DefaultFreeTierLimit.Of(role).Limit)
            {
                return new RefreshEligibility.Skip(SkipReason.FreeTierExceeded);
            }

            return new RefreshEligibility.Refresh();
        }

        /// <summary>The same rule, asked by the level's position instead of its role.</summary>
        public static RefreshEligibility For(UnitView unit, LevelPosition position, bool premium, int unitCountOnLevel, bool needsItemTypes = false)
            => throw new NotImplementedException();
    }
}
