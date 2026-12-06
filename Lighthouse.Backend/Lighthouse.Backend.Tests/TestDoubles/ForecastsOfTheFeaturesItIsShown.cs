using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers the forecast port from the rows of the Features last shown to it, for a test that builds its Features
    /// after the service that asks. A Feature it was not shown has nothing forecast.
    /// </summary>
    public sealed class ForecastsOfTheFeaturesItIsShown : IItemForecastReader
    {
        private Feature[] shown = [];

        public void Show(IEnumerable<Feature> features) => shown = [.. features];

        public Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
            => new ForecastsArrangedForTheFeatures(shown).ForecastsOf(itemIds, parts);
    }
}
