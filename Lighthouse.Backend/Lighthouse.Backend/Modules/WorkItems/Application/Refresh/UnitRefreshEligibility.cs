using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>The one rule that says whether a unit refreshes or is skipped.</summary>
    public static class UnitRefreshEligibility
    {
        public static RefreshEligibility For(UnitView unit, LevelRole role, bool premium, int unitCountOnLevel)
        {
            ArgumentNullException.ThrowIfNull(unit);

            // Declared ahead of the rule, so the scenarios that ask it compile and fail on its answer.
            return null!;
        }
    }
}
