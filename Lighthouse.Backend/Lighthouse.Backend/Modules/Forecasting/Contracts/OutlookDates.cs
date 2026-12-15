using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    // Composes the completion distribution of an outlook from the existing combinators, reimplementing no
    // maths. Separate from DeliveryMetrics so the grain rule is machine-checkable and the mutation gate has a
    // target needing no EF graph. Whether there is a date at all is the completion outlook's answer.
    public static class OutlookDates
    {
        // Null when a part cannot be forecast: the delivery reports "cannot forecast" rather than quietly
        // assuming that part is already done.
        public static AggregatedWhenForecast? Build(List<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
            => Build(ItemOutlook.OfAll(features, forecasts), forecasts);

        // Each Team's rows are folded into one carrier, and the Teams joined, only here where the date is shown.
        public static AggregatedWhenForecast? Build(CompletionOutlook outlook, IReadOnlyDictionary<int, ItemForecast> forecasts) => outlook switch
        {
            CompletionOutlook.ForecastOutlook forecast => (AggregatedWhenForecast)forecast.Combine<WhenForecast>(
                rowsOfOneTeam => CarrierOfOneTeam(rowsOfOneTeam, forecasts),
                teams => new AggregatedWhenForecast(teams)),
            CompletionOutlook.NothingLeftOutlook => new AggregatedWhenForecast([]),
            _ => null,
        };

        /// <summary>The distribution an outlook shows as dates: nothing left reads as today, and an outlook without a forecast has none.</summary>
        public static WhenForecast? DatesOf(CompletionOutlook outlook, IReadOnlyDictionary<int, ItemForecast> forecasts) => outlook switch
        {
            CompletionOutlook.ForecastOutlook => Build(outlook, forecasts),
            CompletionOutlook.NothingLeftOutlook => ItemOutlook.DoneToday(),
            _ => null,
        };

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
