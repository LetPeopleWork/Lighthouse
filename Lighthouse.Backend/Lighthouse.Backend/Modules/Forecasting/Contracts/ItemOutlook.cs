using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// The one place an item's completion outlook is decided: from its own work for an item the Teams work on, and from
    /// the outlooks of the items one level below for an item above the Teams.
    /// </summary>
    public static class ItemOutlook
    {
        /// <summary>The outlook of every Feature blended into one: any Feature that cannot be forecast stops it.</summary>
        public static CompletionOutlook OfAll(IEnumerable<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts)
            => OfAll(features, forecasts, new Dictionary<int, CompletionOutlook>());

        /// <summary>
        /// The outlook of every Feature blended into one, where an item above the Teams brings the outlook blended from the
        /// items below it rather than one from its own work, which it has none of.
        /// </summary>
        public static CompletionOutlook OfAll(IEnumerable<Feature> features, IReadOnlyDictionary<int, ItemForecast> forecasts, IReadOnlyDictionary<int, CompletionOutlook> outlooksOfUpperItems)
            => Blended(features.Select(feature => outlooksOfUpperItems.TryGetValue(feature.Id, out var upper) ? upper : Of(feature, ItemForecast.Of(forecasts, feature.Id))));

        /// <summary>
        /// When one Feature is likely done, read from its work and never from its rows alone: a Team with remaining Work
        /// Items adds its row or, without an honest distribution, its name, and a Team with nothing left adds nothing. An
        /// open Feature without a single Work Item and no default size cannot be forecast. The day-0 row a finished
        /// Feature carries is never read.
        /// </summary>
        public static CompletionOutlook Of(Feature feature, ItemForecast forecast)
        {
            var withoutForecast = forecast.LeafUnitsWithoutForecast(feature.FeatureWork);

            var named = withoutForecast.Select(teamId => CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(teamId)]));
            var forecastRows = feature.FeatureWork
                .Where(work => work.RemainingWorkItems > 0 && !withoutForecast.Contains(work.TeamId))
                .Select(work => forecast.CompletionForecastFor(work.TeamId) is { } row
                    ? CompletionOutlook.Forecast([new ForecastRow(feature.Id, work.TeamId, WhenForecast.EveryRunOf(row))])
                    : CompletionOutlook.NothingLeft);

            var outlook = Blended(named.Concat(forecastRows));

            return outlook is CompletionOutlook.NothingLeftOutlook && feature.HasNoChildWorkItemsYet
                ? CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoWorkItems(feature.Id)])
                : outlook;
        }

        /// <summary>The items whose forecast rows an outlook rests on, each once.</summary>
        public static IEnumerable<int> ItemsForecastIn(CompletionOutlook outlook)
            => outlook is CompletionOutlook.ForecastOutlook forecast ? forecast.Rows.Select(row => row.ItemId).Distinct() : [];

        /// <summary>The Teams an outlook names as having no forecast, each once, in id order.</summary>
        public static IReadOnlyList<int> LeafUnitsWithoutForecastIn(CompletionOutlook outlook)
            => outlook is CompletionOutlook.NoForecastOutlook noForecast
                ? [.. noForecast.Reasons.OfType<NoForecastReason.TeamHasNoForecast>().Select(reason => reason.TeamId).Distinct().Order()]
                : [];

        /// <summary>The chance the Feature is done by a date, from its own work.</summary>
        public static double? LikelihoodOn(Feature feature, ItemForecast forecast, DateTime date, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
            => forecast.LikelihoodOn(date, today, blackoutPeriods, feature.FeatureWork);

        /// <summary>The day an outlook with nothing left reads as: today.</summary>
        public static WhenForecast DoneToday() => new(new Dictionary<int, int> { { 0, 0 } });

        /// <summary>
        /// The outlook of an item above the Teams: nothing is left when it is done and has no children, it cannot be
        /// forecast when it is open and has none, and otherwise its children's outlooks blended.
        /// </summary>
        public static CompletionOutlook OfUpper(int itemId, bool isDone, IReadOnlyCollection<CompletionOutlook> childOutlooks)
        {
            if (childOutlooks.Count > 0)
            {
                return Blended(childOutlooks);
            }

            return isDone
                ? CompletionOutlook.NothingLeft
                : CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoChildren(itemId)]);
        }

        private static CompletionOutlook Blended(IEnumerable<CompletionOutlook> parts)
            => parts.Aggregate(CompletionOutlook.NothingLeft, (blended, part) => blended.Blend(part));
    }
}
