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

        public DeliveryContents(Delivery delivery, IEnumerable<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
        {
            Delivery = delivery;
            this.features = [.. features];
            this.forecasts = forecasts;
            metrics = new DeliveryMetrics(delivery, this.features, forecasts);
        }

        public Delivery Delivery { get; }

        public IReadOnlyList<Feature> Features => features;

        public ItemForecast ForecastOf(Feature feature) => ItemForecast.Of(forecasts, feature.Id);

        public DeliveryMetricsProjection Metrics(DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, params int[] percentiles)
            => metrics.Calculate(today, blackoutPeriods, percentiles);

        public IReadOnlyList<int> LeafUnitsWithoutForecast() => metrics.LeafUnitsWithoutForecast();

        /// <summary>Why the Delivery has no date: one reason per Team that must still finish but has no forecast.</summary>
        public IReadOnlyList<NoForecastReason> ReasonsWithoutForecast()
            => [.. LeafUnitsWithoutForecast().Select(teamId => new NoForecastReason.TeamHasNoForecast(teamId))];

        /// <summary>When every Team is done with the Delivery, or nothing when that cannot be forecast.</summary>
        public WhenForecast? Completion() => DeliveryCompletionForecast.Build(features, forecasts);
    }
}
