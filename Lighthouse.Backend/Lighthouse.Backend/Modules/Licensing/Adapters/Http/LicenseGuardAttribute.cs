using Lighthouse.Backend.Models;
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

        public bool CheckUpperUnitConstraint { get; set; } = false;

        /// <summary>
        /// The route parameter that names the level of the unit. When it is set, the limit of that level is checked, with the
        /// override of that level; a level nobody has is left to the access guard to refuse.
        /// </summary>
        public string? LevelRouteKey { get; set; }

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

            var level = LevelRouteKey is not null && context.RouteData.Values.TryGetValue(LevelRouteKey, out var routed) && int.TryParse(routed?.ToString(), out var number)
                ? LevelId.FromNumber(number)
                : (LevelId?)null;

            if (CheckTeamConstraint || level == LevelId.Team)
            {
                await RefuseAboveTheLimit(context, LevelId.Team, TeamLimitOverride, units => units.TeamCount());
            }

            if (CheckUpperUnitConstraint || level == LevelId.Portfolio)
            {
                await RefuseAboveTheLimit(context, LevelId.Portfolio, UpperUnitLimitOverride, units => units.PortfolioCount());
            }
        }

        private static async Task RefuseAboveTheLimit(AuthorizationFilterContext context, LevelId level, int routeLimit, Func<IUnitReader, int> storedUnits)
        {
            var services = context.HttpContext.RequestServices;
            var units = services.GetService<IUnitReader>();
            var structure = services.GetService<IOrganisationStructureQuery>();
            if (units == null || structure == null)
            {
                context.Result = new StatusCodeResult(500);
                return;
            }

            var role = new UnitId(level, 0).Role;
            if (!FreeTierLimits.For(role, routeLimit).Exceeded(storedUnits(units)))
            {
                return;
            }

            // A route that counts before its create holds one less than the level, yet the reader is told the level's limit.
            var levelLimit = FreeTierLimits.For(role, FreeTierLimits.DefaultFor(role));
            var words = await StructureRead.Of(structure, context.HttpContext.RequestAborted);
            context.Result = new ObjectResult(levelLimit.Message(words.UnitSingularOf(level), words.UnitPluralOf(level)))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
