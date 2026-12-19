using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Licensing.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Licensing.Application
{
    /// <summary>Owns whether a unit may be changed without Premium, by LevelPosition.</summary>
    public static class UnitChangeEligibility
    {
        /// <summary>
        /// With Premium a unit may always be changed. Without it, a unit may be changed while its level is within the free tier,
        /// which freezes every unit above the level right above the Teams. Reading and deleting a unit never ask this.
        /// </summary>
        public static ChangeEligibility For(LevelPosition position, bool premium, int unitCountOnLevel)
            => premium || DefaultFreeTierLimit.Allows(position, unitCountOnLevel)
                ? new ChangeEligibility.May()
                : new ChangeEligibility.Refused(ChangeRefusal.FreeTierExceeded);
    }
}
