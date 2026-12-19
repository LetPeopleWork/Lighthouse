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

        public DeliveryContents(Delivery delivery, IEnumerable<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts, IReadOnlyDictionary<int, UpperItemOutlook>? upperItemOutlooks = null)
        {
            Delivery = delivery;
            this.features = [.. features];
            this.forecasts = forecasts;
            metrics = new DeliveryMetrics(delivery, this.features, forecasts, ItemsAboveTheTeamsOf(upperItemOutlooks));
        }

        public Delivery Delivery { get; }

        private static Dictionary<int, DeliveryMetrics.ItemAboveTheTeams> ItemsAboveTheTeamsOf(IReadOnlyDictionary<int, UpperItemOutlook>? upperItemOutlooks)
            => (upperItemOutlooks ?? new Dictionary<int, UpperItemOutlook>()).ToDictionary(
                upper => upper.Key,
                upper => new DeliveryMetrics.ItemAboveTheTeams(upper.Value.Outlook, new DeliveryMetrics.ChildItems(upper.Value.ItemsBelow, upper.Value.ItemsBelowDone)));

        public IReadOnlyList<Feature> Features => features;

        public ItemForecast ForecastOf(Feature feature) => ItemForecast.Of(forecasts, feature.Id);

        public DeliveryMetricsProjection Metrics(DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, params int[] percentiles)
            => metrics.Calculate(today, blackoutPeriods, percentiles);

        public IReadOnlyList<int> LeafUnitsWithoutForecast() => metrics.LeafUnitsWithoutForecast();

        /// <summary>Why the Delivery has no date: each Team that must still finish without a forecast, and each open Feature without Work Items.</summary>
        public IReadOnlyList<NoForecastReason> ReasonsWithoutForecast() => metrics.ReasonsWithoutForecast();

        /// <summary>When every Team is done with the Delivery, or nothing when that cannot be forecast.</summary>
        public WhenForecast? Completion() => OutlookDates.Build(metrics.Outlook, forecasts);

        /// <summary>The work the Delivery holds and how much of it is still open, each item counted by its child items one level below.</summary>
        public (int Total, int Remaining) Work() => metrics.Work();

        /// <summary>The chance one item of the Delivery is done by its date; the stored per-item list reads the same chance.</summary>
        public double? LikelihoodOf(Feature feature, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
            => metrics.ItemLikelihood(feature, today, blackoutPeriods);
    }
}
