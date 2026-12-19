using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Promises.Domain
{
    /// <summary>
    /// The numbers of a Delivery, worked out from its items, their forecasts and, for an item above the Teams, the outlook of
    /// its child items one level below.
    /// </summary>
    internal sealed class DeliveryMetrics(Delivery delivery, List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts, IReadOnlyDictionary<int, DeliveryMetrics.ItemAboveTheTeams> upperItems)
    {
        private readonly Dictionary<int, CompletionOutlook> outlooksOfUpperItems = upperItems.ToDictionary(upper => upper.Key, upper => upper.Value.Outlook);

        public CompletionOutlook Outlook => ItemOutlook.OfAll(features, forecasts, outlooksOfUpperItems);

        /// <summary>The work the Delivery holds and how much of it is still open, each item counted by its child items.</summary>
        public (int Total, int Remaining) Work()
        {
            var children = features.Select(ChildItemsOf).ToList();

            return (children.Sum(child => child.Total), children.Sum(child => child.Total - child.Done));
        }

        /// <summary>
        /// The chance one item is done by the Delivery date. An item above the Teams has no work of its own, so its chance
        /// follows the blend of its child items, the same blend its dates are read from.
        /// </summary>
        public double? ItemLikelihood(Feature feature, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            if (!upperItems.TryGetValue(feature.Id, out var upper))
            {
                return ItemOutlook.LikelihoodOn(feature, ItemForecast.Of(forecasts, feature.Id), delivery.Date, today, blackoutPeriods);
            }

            if (upper.Outlook is CompletionOutlook.NothingLeftOutlook)
            {
                return 100;
            }

            var dates = OutlookDates.Build(upper.Outlook, forecasts);

            return dates == null ? null : LikelihoodOf(dates, today, blackoutPeriods);
        }

        /// <summary>Why the Delivery has no date: each Team and each item that stops it, named once.</summary>
        public IReadOnlyList<NoForecastReason> ReasonsWithoutForecast()
            => Outlook is CompletionOutlook.NoForecastOutlook noForecast ? [.. noForecast.Reasons] : [];

        // Ids, not names: a Delivery holds no unit's name, so each reader turns these into the one
        // sentence it shows, and a live and an archived Delivery name the same units.
        public IReadOnlyList<int> LeafUnitsWithoutForecast() => ItemOutlook.LeafUnitsWithoutForecastIn(Outlook);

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
                return new DeliveryMetricsProjection(100.0, PercentilesOf(ItemOutlook.DoneToday(), today, blackoutPeriods, percentiles), featureBreakdown, hasSufficientData);
            }

            var deliveryForecast = OutlookDates.Build(outlook, forecasts);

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
                .Select(feature => (Feature: feature, Children: ChildItemsOf(feature)))
                .Where(item => item.Children.Total > 0)
                .Select(item => ToFeatureMetric(item.Feature, item.Children, today, blackoutPeriods))
                .ToList();
        }

        private DeliveryFeatureMetric ToFeatureMetric(Feature feature, ChildItems children, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            var completion = Math.Clamp((double)children.Done / children.Total * 100.0, 0.0, 100.0);

            return new DeliveryFeatureMetric(feature.ReferenceId, feature.Name, completion, ItemLikelihood(feature, today, blackoutPeriods))
            {
                TotalItems = children.Total,
                IsUsingDefaultSize = feature.IsUsingDefaultFeatureSize,
                Url = feature.Url,
            };
        }

        // An item's child items are its Work Items, or for an item above the Teams, which has none of its own, the items
        // directly below it.
        private ChildItems ChildItemsOf(Feature feature)
        {
            if (upperItems.TryGetValue(feature.Id, out var upper))
            {
                return upper.Children;
            }

            var total = feature.FeatureWork.Sum(work => work.TotalWorkItems);

            return new ChildItems(total, total - feature.FeatureWork.Sum(work => work.RemainingWorkItems));
        }

        /// <summary>How many child items one level below an item holds, and how many of them are done.</summary>
        internal readonly record struct ChildItems(int Total, int Done);

        /// <summary>An item above the Teams: the blended outlook of its child items, and how many of them are done.</summary>
        internal sealed record ItemAboveTheTeams(CompletionOutlook Outlook, ChildItems Children);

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
