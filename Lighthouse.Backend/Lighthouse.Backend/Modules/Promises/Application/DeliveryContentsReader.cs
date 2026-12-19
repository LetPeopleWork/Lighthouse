using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>
    /// Reads what Deliveries hold: their Features and what is forecast for them. Each is asked for once, for all the
    /// Deliveries together, so the number of reads does not grow with them. An item above the Teams is read with the
    /// outlook blended from the items below it, and with the forecasts that outlook rests on.
    /// </summary>
    public sealed class DeliveryContentsReader(
        IFeatureWorkReader featureWork,
        IItemForecastReader itemForecasts,
        IUpperItemOutlookReader? upperItemOutlooks = null,
        IOrganisationStructureQuery? structureQuery = null)
    {
        public async Task<IReadOnlyList<DeliveryContents>> ContentsOf(IReadOnlyCollection<Delivery> deliveries)
        {
            int[] featureIds = [.. deliveries.SelectMany(delivery => delivery.FeatureIds).Distinct()];
            var features = (await featureWork.FeaturesWithTheirWork(featureIds)).ToDictionary(feature => feature.Id);
            var outlooksOfUpperItems = await OutlooksOfTheUpperItemsAmong(features.Values);
            int[] forecastIds = [.. featureIds.Concat(ItemsForecastBelow(outlooksOfUpperItems.Values)).Distinct()];
            var forecasts = await itemForecasts.ForecastsOf(forecastIds, ForecastParts.Completion);

            return [.. deliveries.Select(delivery => new DeliveryContents(delivery, HeldBy(delivery, features), forecasts, outlooksOfUpperItems))];
        }

        private async Task<IReadOnlyDictionary<int, UpperItemOutlook>> OutlooksOfTheUpperItemsAmong(IEnumerable<Feature> features)
        {
            if (upperItemOutlooks is null)
            {
                return new Dictionary<int, UpperItemOutlook>();
            }

            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            List<int> upperItemIds = [.. features.Where(feature => feature.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).Select(feature => feature.Id)];

            return upperItemIds.Count == 0 ? new Dictionary<int, UpperItemOutlook>() : await upperItemOutlooks.OutlookOfEach(upperItemIds);
        }

        // The dates of a blended outlook are read from the forecast rows of the items right above the Teams below it.
        private static IEnumerable<int> ItemsForecastBelow(IEnumerable<UpperItemOutlook> outlooks)
            => outlooks.SelectMany(upper => ItemOutlook.ItemsForecastIn(upper.Outlook));

        // A Feature deleted since the Delivery was read is no longer among them.
        private static IEnumerable<Feature> HeldBy(Delivery delivery, Dictionary<int, Feature> features)
            => delivery.FeatureIds.Where(features.ContainsKey).Select(id => features[id]);
    }
}
