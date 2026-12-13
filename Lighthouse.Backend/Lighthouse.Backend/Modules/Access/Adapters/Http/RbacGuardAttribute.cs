using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Modules.Access.Adapters.Http
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class RbacGuardAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public RbacGuardAttribute()
        {
        }

        public RbacGuardAttribute(RbacGuardRequirement requirement)
        {
            Requirement = requirement;
        }

        public RbacGuardRequirement Requirement { get; set; } = RbacGuardRequirement.SystemAdmin;

        public string? ScopeIdRouteKey { get; set; }

        /// <summary>
        /// The route parameter that names the level of the unit. When it is set, <see cref="Requirement"/> is the leaf unit
        /// form of the right and the level decides which unit's right is checked; a level nobody has is not found.
        /// </summary>
        public string? LevelRouteKey { get; set; }

        public bool Check { get; set; } = true;

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (!Check)
            {
                return;
            }

            var rbacAdministrationService = context.HttpContext?.RequestServices
                .GetService<IRbacAdministrationService>();
            if (rbacAdministrationService is null)
            {
                // A plain 403 status, not ForbidResult: ForbidResult needs an authentication scheme, which is absent when authentication is off.
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                return;
            }

            var requirement = Requirement;
            if (LevelRouteKey is not null)
            {
                if (!TryResolveRouteNumber(context, LevelRouteKey, out var levelNumber))
                {
                    context.Result = new StatusCodeResult(StatusCodes.Status500InternalServerError);
                    return;
                }

                if (RequirementAt(LevelId.FromNumber(levelNumber!.Value), Requirement) is not { } atLevel)
                {
                    context.Result = new NotFoundResult();
                    return;
                }

                requirement = atLevel;
            }

            int? scopeId = null;
            if (RequiresScope(requirement) && !TryResolveRouteNumber(context, ScopeIdRouteKey, out scopeId))
            {
                context.Result = new StatusCodeResult(StatusCodes.Status500InternalServerError);
                return;
            }

            var canAccess = await rbacAdministrationService.CanSatisfyRequirementAsync(
                context.HttpContext.User,
                requirement,
                scopeId,
                context.HttpContext?.RequestAborted ?? default);

            if (canAccess)
            {
                return;
            }

            context.Result = IsReadRequirement(requirement)
                ? new NotFoundResult()
                : new ForbidResult();
        }

        public bool RequiresScope() => RequiresScope(Requirement);

        // The leaf unit right at level 1 and the same right on the unit above it at level 2; a right with no level form stays as it is.
        private static RbacGuardRequirement? RequirementAt(LevelId level, RbacGuardRequirement leafUnitRequirement)
        {
            if (level == LevelId.Team)
            {
                return leafUnitRequirement;
            }

            if (level != LevelId.Portfolio)
            {
                return null;
            }

            return leafUnitRequirement switch
            {
                RbacGuardRequirement.TeamRead => RbacGuardRequirement.PortfolioRead,
                RbacGuardRequirement.TeamWrite => RbacGuardRequirement.PortfolioWrite,
                RbacGuardRequirement.CanCreateTeam => RbacGuardRequirement.CanCreatePortfolio,
                _ => leafUnitRequirement,
            };
        }

        private static bool RequiresScope(RbacGuardRequirement requirement)
        {
            return requirement is RbacGuardRequirement.TeamRead
                or RbacGuardRequirement.TeamContribute
                or RbacGuardRequirement.TeamWrite
                or RbacGuardRequirement.PortfolioRead
                or RbacGuardRequirement.PortfolioWrite;
        }

        private static bool IsReadRequirement(RbacGuardRequirement requirement)
        {
            return requirement is RbacGuardRequirement.TeamRead
                or RbacGuardRequirement.TeamContribute
                or RbacGuardRequirement.PortfolioRead;
        }

        private static bool TryResolveRouteNumber(AuthorizationFilterContext context, string? routeKey, out int? scopeId)
        {
            scopeId = null;

            if (string.IsNullOrWhiteSpace(routeKey))
            {
                return false;
            }

            if (!context.RouteData.Values.TryGetValue(routeKey, out var routeValue) || routeValue is null)
            {
                return false;
            }

            if (routeValue is int intValue)
            {
                scopeId = intValue;
                return true;
            }

            if (int.TryParse(routeValue.ToString(), out var parsedValue))
            {
                scopeId = parsedValue;
                return true;
            }

            return false;
        }
    }
}