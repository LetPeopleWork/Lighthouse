using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>A Delivery with the Features it holds and the forecasts a test arranged for them.</summary>
    public static class ContentsOfADelivery
    {
        public static DeliveryContents Of(Delivery delivery) => OfEach(delivery).Single();

        public static List<DeliveryContents> OfEach(params Delivery[] deliveries)
        {
            var forecasts = ForecastsArrangedForTheFeatures.OfEach(deliveries.SelectMany(delivery => delivery.FeaturesItHolds()));

            return [.. deliveries.Select(delivery => new DeliveryContents(delivery, delivery.FeaturesItHolds(), forecasts))];
        }

        /// <summary>A reader that finds the Features of whichever Deliveries the source holds when it is asked, for a test that builds them later.</summary>
        public static DeliveryContentsReader ReadFrom(Func<IEnumerable<Delivery>> deliveries)
        {
            IEnumerable<Feature> TheirFeatures() => deliveries().SelectMany(delivery => delivery.FeaturesItHolds());

            return new(new FeaturesHeldInMemory(TheirFeatures), ForecastsArrangedForTheFeatures.AnsweringFrom(TheirFeatures), NoUpperItemOutlooks(), new Mock<IOrganisationStructureQuery>().Object);
        }

        /// <summary>An outlook reader for Deliveries that hold items right above the Teams only, so no blended outlook is ever found.</summary>
        public static IUpperItemOutlookReader NoUpperItemOutlooks()
        {
            var outlooks = new Mock<IUpperItemOutlookReader>();
            outlooks.Setup(reader => reader.OutlookOfEach(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync(new Dictionary<int, UpperItemOutlook>());
            return outlooks.Object;
        }
    }
}
