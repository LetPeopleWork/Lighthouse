using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Promises.Domain
{
    /// <summary>The numbers of a Delivery, worked out from its Features, their work and their forecasts.</summary>
    internal sealed class DeliveryMetrics(Delivery delivery, List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
    {
        private CompletionOutlook Outlook => DeliveryCompletionForecast.OutlookOf(features, forecasts);

        /// <summary>Why the Delivery has no date: each Team and each item that stops it, named once.</summary>
        public IReadOnlyList<NoForecastReason> ReasonsWithoutForecast()
            => Outlook is CompletionOutlook.NoForecastOutlook noForecast ? [.. noForecast.Reasons] : [];

        // Ids, not names: a Delivery holds no unit's name, so each reader turns these into the one
        // sentence it shows, and a live and an archived Delivery name the same units.
        public IReadOnlyList<int> LeafUnitsWithoutForecast()
        {
            var teamsWithoutForecast = ReasonsWithoutForecast()
                .OfType<NoForecastReason.TeamHasNoForecast>()
                .Select(reason => reason.TeamId)
                .ToHashSet();

            // In the order the Teams first appear in the Delivery's work, not in the order the reasons were found.
            return [.. features
                .SelectMany(feature => feature.FeatureWork)
                .Select(work => work.TeamId)
                .Distinct()
                .Where(teamsWithoutForecast.Contains)];
        }

        public DeliveryMetricsProjection Calculate(DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, params int[] percentiles)
        {
            var featureBreakdown = CalculateFeatureBreakdown(today, blackoutPeriods);
            var hasSufficientData = HasSufficientDataAcrossContributingFeatures();

            if (features.Count == 0)
            {
                return new DeliveryMetricsProjection(0.0, [], featureBreakdown, hasSufficientData);
            }

            var outlook = Outlook;

            if (outlook is CompletionOutlook.NothingLeftOutlook)
            {
                return new DeliveryMetricsProjection(100.0, PercentilesOf(DayZeroMarker, today, blackoutPeriods, percentiles), featureBreakdown, hasSufficientData);
            }

            var deliveryForecast = DeliveryCompletionForecast.Build(outlook, forecasts);

            // A part that cannot be forecast makes the whole delivery un-forecastable: reporting a number
            // for the rest would quietly ignore work that must still happen.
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

        // A delivery whose work is all done reports today rather than a stale future date.
        private static WhenForecast DayZeroMarker => new(new Dictionary<int, int> { { 0, 0 } });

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
