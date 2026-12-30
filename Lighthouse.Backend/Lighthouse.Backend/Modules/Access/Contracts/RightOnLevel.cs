using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>
    /// Which right counts on which level. A right is written in its leaf unit form, and every level above the leaf units
    /// takes the upper unit form until rights per level exist. A right with no form on a level is not offered there, so the
    /// unit is not found, and a right added later is refused on every level until it is mapped here.
    /// </summary>
    public static class RightOnLevel
    {
        public static RbacGuardRequirement? For(LevelId level, RbacGuardRequirement leafUnitRight)
        {
            if (level == LevelId.Team)
            {
                return leafUnitRight switch
                {
                    RbacGuardRequirement.TeamRead or RbacGuardRequirement.TeamWrite or RbacGuardRequirement.TeamContribute
                        or RbacGuardRequirement.CanCreateTeam => leafUnitRight,
                    RbacGuardRequirement.SystemAdmin or RbacGuardRequirement.SystemAdminOrBootstrap
                        or RbacGuardRequirement.AnyScopedAdmin or RbacGuardRequirement.CanDeleteUnit => leafUnitRight,
                    _ => null,
                };
            }

            if (!level.IsUpper)
            {
                return null;
            }

            return leafUnitRight switch
            {
                RbacGuardRequirement.TeamRead => RbacGuardRequirement.PortfolioRead,
                RbacGuardRequirement.TeamWrite => RbacGuardRequirement.PortfolioWrite,
                RbacGuardRequirement.CanCreateTeam => RbacGuardRequirement.CanCreatePortfolio,
                RbacGuardRequirement.SystemAdmin or RbacGuardRequirement.SystemAdminOrBootstrap
                    or RbacGuardRequirement.AnyScopedAdmin or RbacGuardRequirement.CanDeleteUnit => leafUnitRight,
                _ => null,
            };
        }

        /// <summary>Whether the right can only be checked once it is said for which unit.</summary>
#pragma warning disable CS8524 // Every named right has an arm, so a new one stops the build; an int cast outside the enum is no right.
        public static bool IsOnAUnit(RbacGuardRequirement right) => right switch
        {
            RbacGuardRequirement.TeamRead or RbacGuardRequirement.TeamWrite or RbacGuardRequirement.TeamContribute
                or RbacGuardRequirement.PortfolioRead or RbacGuardRequirement.PortfolioWrite => true,
            RbacGuardRequirement.SystemAdmin or RbacGuardRequirement.SystemAdminOrBootstrap or RbacGuardRequirement.AnyScopedAdmin
                or RbacGuardRequirement.CanCreateTeam or RbacGuardRequirement.CanCreatePortfolio or RbacGuardRequirement.CanDeleteUnit => false,
        };
#pragma warning restore CS8524
    }
}
