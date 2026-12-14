using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Promises.Domain
{
    // Composes a delivery's completion distribution from the existing combinators, reimplementing no
    // maths. Separate from DeliveryMetrics so the grain rule is machine-checkable and the mutation gate has a
    // target needing no EF graph. Whether there is a date at all is the completion outlook's answer.
    internal static class DeliveryCompletionForecast
    {
        // Enumerated FROM FeatureWork.Where(RemainingWorkItems > 0), then LEFT JOINed to Forecasts -
        // never the reverse and never a cartesian product of teams x features.
        // FeatureWork is the authoritative pair set; Forecasts is a derived, lagging projection of it.
        public static List<DeliveryForecastRow> ContributingRows(List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
        {
            return features.SelectMany(feature => RowsFor(feature, ItemForecast.Of(forecasts, feature.Id))).ToList();
        }

        /// <summary>The outlook of every Feature blended into one: any Feature that cannot be forecast stops it.</summary>
        public static CompletionOutlook OutlookOf(IEnumerable<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
            => Blended(features.Select(feature => OutlookOf(feature, ItemForecast.Of(forecasts, feature.Id))));

        /// <summary>
        /// When one Feature is likely done, read from its work and never from its rows alone: a Team with remaining Work
        /// Items adds its row or, without an honest distribution, its name, and a Team with nothing left adds nothing. An
        /// open Feature without a single Work Item and no default size cannot be forecast. The day-0 row a finished
        /// Feature carries is never read.
        /// </summary>
        public static CompletionOutlook OutlookOf(Feature feature, ItemForecast forecast)
        {
            var outlook = Blended(feature.FeatureWork
                .Where(work => work.RemainingWorkItems > 0)
                .Select(work => OutlookOfTeam(feature.Id, work.TeamId, forecast)));

            return outlook is CompletionOutlook.NothingLeftOutlook && feature.HasNoChildWorkItemsYet
                ? CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoWorkItems(feature.Id)])
                : outlook;
        }

        private static CompletionOutlook OutlookOfTeam(int featureId, int teamId, ItemForecast forecast)
            => forecast.CompletionForecastFor(teamId) is { } row
                ? CompletionOutlook.Forecast([new ForecastRow(featureId, teamId, WhenForecast.EveryRunOf(row))])
                : CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(teamId)]);

        private static CompletionOutlook Blended(IEnumerable<CompletionOutlook> parts)
            => parts.Aggregate(CompletionOutlook.NothingLeft, (blended, part) => blended.Blend(part));

        // Null when a part cannot be forecast: the delivery reports "cannot forecast" rather than quietly
        // assuming that part is already done.
        public static AggregatedWhenForecast? Build(List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
            => Build(OutlookOf(features, forecasts), forecasts);

        // Each Team's rows are folded into one carrier, and the Teams joined, only here where the date is shown.
        public static AggregatedWhenForecast? Build(CompletionOutlook outlook, IReadOnlyDictionary<int, ItemForecast> forecasts) => outlook switch
        {
            CompletionOutlook.ForecastOutlook forecast => (AggregatedWhenForecast)forecast.Combine<WhenForecast>(
                rowsOfOneTeam => CarrierOfOneTeam(rowsOfOneTeam, forecasts),
                teams => new AggregatedWhenForecast(teams)),
            CompletionOutlook.NothingLeftOutlook => new AggregatedWhenForecast([]),
            _ => null,
        };

        // The whole-feature day-0 sentinel names no team, so it matches no pair and a null-keyed bucket is
        // unrepresentable.
        private static IEnumerable<DeliveryForecastRow> RowsFor(Feature feature, ItemForecast forecast)
        {
            return feature.FeatureWork
                .Where(work => work.RemainingWorkItems > 0)
                .Select(work => new DeliveryForecastRow(work.TeamId, forecast.CompletionRowOf(work.TeamId)));
        }

        // A row is only made from a Team's completion row, so each row finds its own again.
        private static WhenForecast CarrierOfOneTeam(IReadOnlyList<ForecastRow> rows, IReadOnlyDictionary<int, ItemForecast> forecasts)
            => CarrierFor([.. rows.Select(row => ItemForecast.Of(forecasts, row.ItemId).CompletionRowOf(row.TeamId)!)]);

        // Within a bucket the metadata composes exactly as AggregatedWhenForecast composes it across
        // buckets, so a delivery whose teams work more than one feature keeps its filter indicator.
        private static WhenForecast CarrierFor(List<WhenForecast> contributors)
        {
            var summaries = contributors
                .Where(forecast => !string.IsNullOrWhiteSpace(forecast.ExcludedSummary))
                .Select(forecast => forecast.ExcludedSummary!)
                .Distinct()
                .ToList();

            // The carrier keeps the runs its Team did not finish as a histogram entry of their own, so
            // it reaches the aggregate across Teams holding every run rather than only the finished ones.
            return new WhenForecast(ComonotonicCompletionDistribution.Min(contributors.Select(WhenForecast.EveryRunOf)))
            {
                NumberOfItems = contributors.Sum(forecast => forecast.NumberOfItems),
                CreationTime = contributors.Min(forecast => forecast.CreationTime),
                FilterApplied = contributors.Exists(forecast => forecast.FilterApplied),
                ExcludedSummary = summaries.Count == 0 ? null : string.Join("; ", summaries),
            };
        }
    }
}
