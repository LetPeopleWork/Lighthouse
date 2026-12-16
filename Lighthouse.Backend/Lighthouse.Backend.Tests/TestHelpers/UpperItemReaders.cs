using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// The product's walk below items for a harness that does not register the forecasting module, so an upper unit built
    /// from that harness finds its Teams the way the product does, over the harness's own database.
    /// </summary>
    public static class UpperItemReaders
    {
        public static IUpperItemOutlookReader Of(IServiceProvider provider)
            => provider.GetService<IUpperItemOutlookReader>() ?? Built(provider);

        /// <summary>A new walk over the harness's database, for a harness that registers it as its reader.</summary>
        public static IUpperItemOutlookReader Built(IServiceProvider provider)
            => new UpperItemOutlooks(
                    provider.GetService<IFeatureWorkReader>() ?? new FeatureWorkReader(provider.GetRequiredService<LighthouseAppContext>()),
                    provider.GetService<IItemForecastReader>() ?? Mock.Of<IItemForecastReader>(),
                    provider.GetService<IOrganisationStructureQuery>());
    }
}
