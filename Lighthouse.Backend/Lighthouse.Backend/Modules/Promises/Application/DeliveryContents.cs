using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Domain;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>One Delivery with the Features it holds and what is forecast for them.</summary>
    public sealed class DeliveryContents
    {
        private readonly List<Feature> features;

        private readonly IReadOnlyDictionary<int, ItemForecast> forecasts;

        private readonly DeliveryMetrics metrics;

        private readonly IReadOnlyDictionary<int, UpperItemOutlook> upperItemOutlooks;

        public DeliveryContents(Delivery delivery, IEnumerable<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts, IReadOnlyDictionary<int, UpperItemOutlook>? upperItemOutlooks = null)
        {
            Delivery = delivery;
            this.features = [.. features];
            this.forecasts = forecasts;
            this.upperItemOutlooks = upperItemOutlooks ?? new Dictionary<int, UpperItemOutlook>();
            metrics = new DeliveryMetrics(delivery, this.features, forecasts, this.upperItemOutlooks.ToDictionary(upper => upper.Key, upper => upper.Value.Outlook));
        }

        public Delivery Delivery { get; }

        public IReadOnlyList<Feature> Features => features;

        public ItemForecast ForecastOf(Feature feature) => ItemForecast.Of(forecasts, feature.Id);

        public DeliveryMetricsProjection Metrics(DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, params int[] percentiles)
            => metrics.Calculate(today, blackoutPeriods, percentiles);

        public IReadOnlyList<int> LeafUnitsWithoutForecast() => metrics.LeafUnitsWithoutForecast();

        /// <summary>Why the Delivery has no date: each Team that must still finish without a forecast, and each open Feature without Work Items.</summary>
        public IReadOnlyList<NoForecastReason> ReasonsWithoutForecast() => metrics.ReasonsWithoutForecast();

        /// <summary>When every Team is done with the Delivery, or nothing when that cannot be forecast.</summary>
        public WhenForecast? Completion() => OutlookDates.Build(metrics.Outlook, forecasts);

        /// <summary>
        /// The work the Delivery holds and how much of it is still open, counted one level below each item: its Work Items,
        /// or for an item above the Teams, which has no Work Items of its own, the items directly below it.
        /// </summary>
        public (int Total, int Remaining) Work()
        {
            var total = 0;
            var remaining = 0;

            foreach (var feature in features)
            {
                if (upperItemOutlooks.TryGetValue(feature.Id, out var upper))
                {
                    total += upper.ItemsBelow;
                    remaining += upper.ItemsBelow - upper.ItemsBelowDone;
                    continue;
                }

                total += feature.WorkItemsTotal;
                remaining += feature.WorkItemsTotal - feature.WorkItemsDone;
            }

            return (total, remaining);
        }
    }
}
