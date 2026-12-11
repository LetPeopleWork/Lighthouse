using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>
    /// Reads what Deliveries hold: their Features and what is forecast for them. Each is asked for once, for all the
    /// Deliveries together, so the number of reads does not grow with them.
    /// </summary>
    public sealed class DeliveryContentsReader(IFeatureWorkReader featureWork, IItemForecastReader itemForecasts)
    {
        public async Task<IReadOnlyList<DeliveryContents>> ContentsOf(IReadOnlyCollection<Delivery> deliveries)
        {
            int[] featureIds = [.. deliveries.SelectMany(delivery => delivery.FeatureIds).Distinct()];
            var features = (await featureWork.FeaturesWithTheirWork(featureIds)).ToDictionary(feature => feature.Id);
            var forecasts = await itemForecasts.ForecastsOf(featureIds, ForecastParts.Completion);

            return [.. deliveries.Select(delivery => new DeliveryContents(delivery, HeldBy(delivery, features), forecasts))];
        }

        // A Feature deleted since the Delivery was read is no longer among them.
        private static IEnumerable<Feature> HeldBy(Delivery delivery, Dictionary<int, Feature> features)
            => delivery.FeatureIds.Where(features.ContainsKey).Select(id => features[id]);
    }
}
