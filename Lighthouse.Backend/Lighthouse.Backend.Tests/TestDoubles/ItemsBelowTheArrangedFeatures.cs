using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// The product's walk below items, over the Features a controller test arranged in memory, which have nothing below
    /// them: so a unit's Teams are those working on its own Features, as on the level right above the Teams.
    /// </summary>
    public static class ItemsBelowTheArrangedFeatures
    {
        public static IUpperItemOutlookReader Over(Func<IEnumerable<Feature>> arranged)
            => new UpperItemOutlooks(new FeaturesHeldInMemory(arranged), Mock.Of<IItemForecastReader>());
    }
}
