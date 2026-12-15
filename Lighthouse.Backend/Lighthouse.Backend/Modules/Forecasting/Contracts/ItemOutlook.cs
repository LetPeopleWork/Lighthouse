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
            => Blended(features.Select(feature => Of(feature, ItemForecast.Of(forecasts, feature.Id))));

        /// <summary>
        /// When one Feature is likely done, read from its work and never from its rows alone: a Team with remaining Work
        /// Items adds its row or, without an honest distribution, its name, and a Team with nothing left adds nothing. An
        /// open Feature without a single Work Item and no default size cannot be forecast. The day-0 row a finished
        /// Feature carries is never read.
        /// </summary>
        public static CompletionOutlook Of(Feature feature, ItemForecast forecast)
        {
            var outlook = Blended(feature.FeatureWork
                .Where(work => work.RemainingWorkItems > 0)
                .Select(work => OfTeam(feature.Id, work.TeamId, forecast)));

            return outlook is CompletionOutlook.NothingLeftOutlook && feature.HasNoChildWorkItemsYet
                ? CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoWorkItems(feature.Id)])
                : outlook;
        }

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

        private static CompletionOutlook OfTeam(int featureId, int teamId, ItemForecast forecast)
            => forecast.CompletionForecastFor(teamId) is { } row
                ? CompletionOutlook.Forecast([new ForecastRow(featureId, teamId, WhenForecast.EveryRunOf(row))])
                : CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(teamId)]);

        private static CompletionOutlook Blended(IEnumerable<CompletionOutlook> parts)
            => parts.Aggregate(CompletionOutlook.NothingLeft, (blended, part) => blended.Blend(part));
    }
}
