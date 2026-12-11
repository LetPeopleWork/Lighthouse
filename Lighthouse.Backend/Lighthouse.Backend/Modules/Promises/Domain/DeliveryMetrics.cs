using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Promises.Domain
{
    /// <summary>The numbers of a Delivery, worked out from its Features, their work and their forecasts.</summary>
    internal sealed class DeliveryMetrics(Delivery delivery, List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
    {
        // Ids, not names: a Delivery holds no unit's name, so each reader turns these into the one
        // sentence it shows, and a live and an archived Delivery name the same units.
        public IReadOnlyList<int> LeafUnitsWithoutForecast()
            => [.. features
                .SelectMany(feature => ItemForecast.Of(forecasts, feature.Id).LeafUnitsWithoutForecast(feature.FeatureWork))
                .Distinct()];

        public DeliveryMetricsProjection Calculate(DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, params int[] percentiles)
        {
            var featureBreakdown = CalculateFeatureBreakdown(today, blackoutPeriods);
            var hasSufficientData = HasSufficientDataAcrossContributingFeatures();

            if (features.Count == 0)
            {
                return new DeliveryMetricsProjection(0.0, [], featureBreakdown, hasSufficientData);
            }

            // One un-forecastable feature makes the whole delivery un-forecastable - reporting a number
            // for the rest would quietly ignore work that must still happen.
            //
            // Stryker disable once all: since the row-set guard below also rejects a missing or
            // zero-trial row, the two detect the same condition and mutating this one is unobservable.
            // It stays because it asks the question one Feature at a time, which is how the rule is
            // stated, and because it runs first.
            if (features.Exists(feature => !ItemForecast.Of(forecasts, feature.Id).CanBeForecast(feature.FeatureWork)))
            {
                return new DeliveryMetricsProjection(null, [], featureBreakdown, hasSufficientData);
            }

            if (!HasRemainingWork())
            {
                return new DeliveryMetricsProjection(100.0, PercentilesOf(DayZeroMarker, today, blackoutPeriods, percentiles), featureBreakdown, hasSufficientData);
            }

            // The check above answers the same question a feature at a time, but this is the one place
            // that asks it of the rows the arithmetic actually consumes. Keeping both means the two
            // cannot come to disagree about what can be forecast without something failing loudly.
            var deliveryForecast = DeliveryCompletionForecast.Build(features, forecasts);

            if (deliveryForecast == null)
            {
                return new DeliveryMetricsProjection(null, [], featureBreakdown, hasSufficientData);
            }

            return new DeliveryMetricsProjection(
                LikelihoodOf(deliveryForecast, today, blackoutPeriods),
                PercentilesOf(deliveryForecast, today, blackoutPeriods, percentiles),
                featureBreakdown,
                hasSufficientData);
        }

        // ForecastService emits this shape for a feature with nothing left to do, so a delivery whose
        // work is all done reports today rather than a stale future date.
        private static WhenForecast DayZeroMarker => new(new Dictionary<int, int> { { 0, 0 } });

        private bool HasRemainingWork()
        {
            return features.Exists(StillHasWork);
        }

        // Features with nothing left to do are left out on purpose. A finished feature carries the
        // day-0 marker ForecastService emits, which names no team, and the flag never gets set on it -
        // so counting it would report "not enough history" about a feature nobody ever asked about.
        private bool HasSufficientDataAcrossContributingFeatures()
        {
            return features.Where(StillHasWork).All(feature => ItemForecast.Of(forecasts, feature.Id).RestsOnEnoughHistory());
        }

        // Per pair rather than summed, so this cannot disagree with the row set about what "nothing
        // left to do" means.
        private static bool StillHasWork(Feature feature)
        {
            return feature.FeatureWork.Exists(work => work.RemainingWorkItems > 0);
        }

        private double LikelihoodOf(WhenForecast forecast, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            // Mirrors ItemForecast.LikelihoodOn's `date != default` short-circuit, which the delivery
            // used to inherit through the deleted governing-feature call. Reachable only through the EF
            // parameterless constructor.
            if (delivery.Date == default)
            {
                return 100;
            }

            return forecast.GetLikelihood(blackoutPeriods.CountWorkingDays(InstanceCalendar.AsUtcMidnight(today), delivery.Date));
        }

        private static List<DeliveryWhenPercentile> PercentilesOf(WhenForecast forecast, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, int[] percentiles)
        {
            return percentiles
                .Select(percentile => ToWhenPercentile(forecast, percentile, today, blackoutPeriods))
                .ToList();
        }

        private List<DeliveryFeatureMetric> CalculateFeatureBreakdown(DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            return features
                .Where(feature => feature.FeatureWork.Sum(work => work.TotalWorkItems) > 0)
                .Select(feature => ToFeatureMetric(feature, ItemForecast.Of(forecasts, feature.Id), today, blackoutPeriods))
                .ToList();
        }

        private DeliveryFeatureMetric ToFeatureMetric(Feature feature, ItemForecast forecast, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            var totalItems = feature.FeatureWork.Sum(work => work.TotalWorkItems);
            var remainingItems = feature.FeatureWork.Sum(work => work.RemainingWorkItems);
            var completion = Math.Clamp((double)(totalItems - remainingItems) / totalItems * 100.0, 0.0, 100.0);

            return new DeliveryFeatureMetric(feature.ReferenceId, feature.Name, completion, forecast.LikelihoodOn(delivery.Date, today, blackoutPeriods, feature.FeatureWork))
            {
                TotalItems = totalItems,
                IsUsingDefaultSize = feature.IsUsingDefaultFeatureSize,
                Url = feature.Url,
            };
        }

        private static DeliveryWhenPercentile ToWhenPercentile(WhenForecast forecast, int percentile, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            var reading = forecast.GetPercentile(percentile);

            return new DeliveryWhenPercentile(percentile, reading.ExpectedDateFrom(today, blackoutPeriods), forecast.FilterApplied, forecast.ExcludedSummary)
            {
                BeyondHorizon = reading.IsBeyondHorizon,
                HorizonYears = ForecastHorizon.Years,
            };
        }
    }
}
