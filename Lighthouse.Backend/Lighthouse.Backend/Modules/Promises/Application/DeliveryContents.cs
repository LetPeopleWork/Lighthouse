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
        /// The items directly below an item above the Teams, and how many of them are still open; nothing for an item the
        /// Teams work on, whose work is counted in its Work Items.
        /// </summary>
        public (int Total, int Remaining)? ItemsBelow(Feature feature)
            => upperItemOutlooks.TryGetValue(feature.Id, out var upper) ? (upper.ItemsBelow, upper.ItemsBelow - upper.ItemsBelowDone) : null;
    }
}
