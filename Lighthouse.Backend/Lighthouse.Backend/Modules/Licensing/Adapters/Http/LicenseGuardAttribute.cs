using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Licensing.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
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

        public int PortfolioLimitOverride { get; set; } = FreeTierLimits.DefaultFor(LevelRole.FeatureLevel);

        public bool CheckPortfolioConstraint { get; set; } = false;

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

            if (CheckTeamConstraint)
            {
                await RefuseAboveTheLimit<Team>(context, UnitId.TeamLevel, TeamLimitOverride);
            }

            if (CheckPortfolioConstraint)
            {
                await RefuseAboveTheLimit<Portfolio>(context, UnitId.PortfolioLevel, PortfolioLimitOverride);
            }
        }

        private static async Task RefuseAboveTheLimit<TEntity>(AuthorizationFilterContext context, string level, int routeLimit)
            where TEntity : class, IEntity
        {
            var services = context.HttpContext.RequestServices;
            var repository = services.GetService<IRepository<TEntity>>();
            var structure = services.GetService<IOrganisationStructureQuery>();
            if (repository == null || structure == null)
            {
                context.Result = new StatusCodeResult(500);
                return;
            }

            var role = new UnitId(level, 0).Role;
            if (!FreeTierLimits.For(role, routeLimit).Exceeded(repository.GetAll().Count()))
            {
                return;
            }

            // A route that counts before its create holds one less than the level, yet the reader is told the level's limit.
            var levelLimit = FreeTierLimits.For(role, FreeTierLimits.DefaultFor(role));
            var (singular, plural) = await UnitWordsOf(structure, level, context.HttpContext.RequestAborted);
            context.Result = new ObjectResult(levelLimit.Message(singular, plural))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }

        private static async Task<(string Singular, string Plural)> UnitWordsOf(IOrganisationStructureQuery structure, string level, CancellationToken cancellationToken)
            => await structure.Structure(cancellationToken) switch
            {
                StructureRead.Migrated migrated when migrated.Structure.Levels.FirstOrDefault(view => view.Level == level) is { } view => (view.UnitSingular, view.UnitPlural),
                _ => (level, $"{level}s"),
            };
    }
}
