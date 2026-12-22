using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// An old Team or Portfolio controller as the product builds it: over the unit controller, whose endpoints are
    /// made from what the container holds.
    /// </summary>
    public static class UnitControllers
    {
        public static TController Of<TController>(IServiceProvider provider)
            where TController : ControllerBase
        {
            var leaf = typeof(TController) == typeof(TeamController) ? ActivatorUtilities.CreateInstance<LeafUnitEndpoints>(provider) : null!;
            var upper = typeof(TController) == typeof(PortfolioController) ? ActivatorUtilities.CreateInstance<UpperUnitEndpoints>(provider, UpperItemReaders.Of(provider), OpenToTheReader.EveryUnitOf(provider)) : null!;
            var units = new UnitController(
                leaf,
                upper,
                provider.GetService<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IUnitReader>() ?? Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IUnitReader>(),
                new SettingBodies(Options.Create(new JsonOptions())),
                provider.GetService<IFeatureListService>() ?? Mock.Of<IFeatureListService>(),
                null!);

            if (typeof(TController) == typeof(TeamsController) || typeof(TController) == typeof(PortfoliosController))
            {
                var collections = new UnitsController(
                    typeof(TController) == typeof(TeamsController) ? ActivatorUtilities.CreateInstance<LeafUnitCollectionEndpoints>(provider) : null!,
                    typeof(TController) == typeof(PortfoliosController) ? ActivatorUtilities.CreateInstance<UpperUnitCollectionEndpoints>(provider, UpperItemReaders.Of(provider), OpenToTheReader.EveryUnitOf(provider)) : null!,
                    new SettingBodies(Options.Create(new JsonOptions())));
                return (TController)Activator.CreateInstance(typeof(TController), collections)!;
            }

            return (TController)Activator.CreateInstance(typeof(TController), units)!;
        }
    }
}
