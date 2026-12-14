using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Hands a round the forecast of each Feature the repository double holds, built over that Feature's own rows, so
    /// what the round replaces lands on the Feature where an arrangement reads it back; saving saves the repository.
    /// A Feature the repository does not hold has nothing forecast.
    /// </summary>
    public sealed class ForecastsKeptOnTheFeatures(IFeatureRepository features) : IItemForecastStore
    {
        public Task ConfirmForecastsAsOf(IReadOnlyCollection<int> itemIds, DateTime confirmedAt, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsToReplace(IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken)
        {
            var held = features.FeaturesWithIds(itemIds) ?? [];

            IReadOnlyDictionary<int, ItemForecast> answer = itemIds.Distinct().ToDictionary(
                id => id,
                id => held.FirstOrDefault(feature => feature.Id == id) is { } carrier ? ForecastsArrangedForTheFeatures.Of(carrier) : ItemForecast.None(id));

            return Task.FromResult(answer);
        }

        public Task DropCompletionRowsOf(IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken)
        {
            foreach (var feature in features.FeaturesWithIds(itemIds) ?? [])
            {
                ForecastsArrangedForTheFeatures.CompletionRowsOf(feature).Clear();
            }

            return features.Save();
        }

        public Task SaveReplaced(CancellationToken cancellationToken) => features.Save();
    }
}
