using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Promises.Application;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>A Delivery with the Features it holds and the forecasts a test arranged for them.</summary>
    public static class ContentsOfADelivery
    {
        public static DeliveryContents Of(Delivery delivery) => OfEach(delivery).Single();

        public static List<DeliveryContents> OfEach(params Delivery[] deliveries)
        {
            var forecasts = ForecastsArrangedForTheFeatures.OfEach(deliveries.SelectMany(delivery => delivery.Features));

            return [.. deliveries.Select(delivery => new DeliveryContents(delivery, delivery.Features, forecasts))];
        }
    }
}
