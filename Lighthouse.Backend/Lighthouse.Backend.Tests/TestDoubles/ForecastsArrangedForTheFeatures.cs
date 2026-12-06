using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers the forecast port from the rows the given Features carry, so an arrangement that fills a Feature's rows
    /// keeps its meaning. A Feature it was not given has nothing forecast.
    /// </summary>
    public sealed class ForecastsArrangedForTheFeatures(params Feature[] features) : IItemForecastReader
    {
        public Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
        {
            IReadOnlyDictionary<int, ItemForecast> answer = itemIds
                .Distinct()
                .ToDictionary(id => id, id => features.FirstOrDefault(feature => feature.Id == id) is { } carrier ? Of(carrier) : ItemForecast.None(id));

            return Task.FromResult(answer);
        }

        public static ItemForecast Of(Feature feature) => new(feature.Id, feature.Forecasts, feature.StartForecasts);

        public static IReadOnlyDictionary<int, ItemForecast> OfEach(IEnumerable<Feature> carriers)
            => carriers.GroupBy(feature => feature.Id).ToDictionary(group => group.Key, group => Of(group.First()));
    }
}
