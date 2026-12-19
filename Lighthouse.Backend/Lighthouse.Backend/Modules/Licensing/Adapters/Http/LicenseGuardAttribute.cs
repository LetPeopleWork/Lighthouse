using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Licensing.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Lighthouse.Backend.Modules.Licensing.Adapters.Http
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class LicenseGuardAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public bool RequirePremium { get; set; } = false;

        public bool CheckTeamConstraint { get; set; } = false;

        public int TeamLimitOverride { get; set; } = FreeTierLimits.DefaultFor(LevelRole.Leaf);

        public int UpperUnitLimitOverride { get; set; } = FreeTierLimits.DefaultFor(LevelRole.FeatureLevel);

        /// <summary>Checks the level right above the Teams, where the legacy routes of the upper units sit.</summary>
        public bool CheckUpperUnitConstraint { get; set; } = false;

        /// <summary>
        /// The route parameter that names the level of the unit. When it is set, the unit's level is checked, with the
        /// override of its place; a level nobody has is left to the access guard to refuse.
        /// </summary>
        public string? LevelRouteKey { get; set; }

        /// <summary>
        /// The route parameter that names the upper unit a legacy route changes. When it is set, the stored unit's own level
        /// is judged, whatever level it is on.
        /// </summary>
        public string? UnitIdRouteKey { get; set; }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var licenseService = context.HttpContext.RequestServices.GetService<ILicenseService>();
            if (licenseService == null)
            {
                context.Result = new StatusCodeResult(500);
                return;
            }

            if (licenseService.CanUsePremiumFeatures())
            {
                return;
            }

            if (RequirePremium)
            {
                context.Result = new ObjectResult("Access Denied: Premium Features Required")
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                };

                return;
            }

            var routed = LevelRouteKey is not null && context.RouteData.Values.TryGetValue(LevelRouteKey, out var value) && int.TryParse(value?.ToString(), out var number)
                ? LevelId.FromNumber(number)
                : (LevelId?)null;

            if (CheckTeamConstraint || CheckUpperUnitConstraint || routed is not null)
            {
                await RefuseWhatTheFreeTierDoesNotAllow(context, routed);
            }
        }

        private LevelPosition LegacyRoutePosition() => CheckTeamConstraint ? LevelPosition.Leaf : LevelPosition.RightAboveTheLeaf;

        private async Task RefuseWhatTheFreeTierDoesNotAllow(AuthorizationFilterContext context, LevelId? routed)
        {
            var services = context.HttpContext.RequestServices;
            var units = services.GetService<IUnitReader>();
            var structure = services.GetService<IOrganisationStructureQuery>();
            if (units == null || structure == null)
            {
                context.Result = new StatusCodeResult(500);
                return;
            }

            var read = await StructureRead.Of(structure, context.HttpContext.RequestAborted);
            if (routed is null && UnitIdRouteKey is not null && context.RouteData.Values.TryGetValue(UnitIdRouteKey, out var unitNumber) && int.TryParse(unitNumber?.ToString(), out var upperUnitId))
            {
                // A unit nobody stored is left to the controller to answer as not found.
                if (units.FindUpperUnit(upperUnitId) is not { } storedUnit)
                {
                    return;
                }

                routed = LevelId.Of(storedUnit);
            }

            var level = routed ?? (CheckTeamConstraint ? LevelId.Team : read.LevelRightAboveTheLeafUnits ?? LevelId.Portfolio);
            var position = read.PositionOf(level) ?? (routed is null ? LegacyRoutePosition() : null);
            if (position is null)
            {
                return;
            }

            var role = position.IsLeaf ? LevelRole.Leaf : LevelRole.FeatureLevel;
            var routeLimit = position.IsLeaf ? TeamLimitOverride : UpperUnitLimitOverride;
            var stored = read.UnitCountOf(level) ?? (position.IsLeaf ? units.TeamCount() : units.PortfolioCount());

            // A route that counts before its create holds one less than the level, so the unit being created is counted in.
            var counted = stored + FreeTierLimits.DefaultFor(role) - routeLimit;
            if (UnitChangeEligibility.For(position, false, counted) is ChangeEligibility.May)
            {
                return;
            }

            var singular = read.UnitSingularOf(level);
            var plural = read.UnitPluralOf(level);
            context.Result = new ObjectResult(position.IsLeaf || position.IsRightAboveTheLeaf
                ? FreeTierLimits.For(role, FreeTierLimits.DefaultFor(role)).Message(singular, plural)
                : $"Free users cannot add or change {plural}.")
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
