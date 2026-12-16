using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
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
        {
            var work = new Mock<IFeatureWorkReader>();
            work.Setup(reader => reader.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => [.. arranged().Where(feature => ids.Contains(feature.Id))]);
            work.Setup(reader => reader.ChildrenOf(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => ids.Distinct().ToDictionary(id => id, _ => (IReadOnlyList<Feature>)[]));

            return new UpperItemOutlooks(work.Object, Mock.Of<IItemForecastReader>());
        }
    }
}
