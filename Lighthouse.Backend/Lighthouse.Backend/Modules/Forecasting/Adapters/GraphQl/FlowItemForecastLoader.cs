using GreenDonut;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>
    /// The forecasts of all Features asked about at the same time, read at once. Each load has services of its own, so two
    /// loads share no database context. Who asks is known to the services of the request only.
    /// </summary>
    public class FlowItemForecastLoader(
        RequestCaller caller,
        IServiceScopeFactory scopes,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : BatchDataLoader<int, ItemForecastAnswer?>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<int, ItemForecastAnswer?>> LoadBatchAsync(IReadOnlyList<int> keys, CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;

            var features = WithTheOneNothingHolds(keys, await services.GetRequiredService<IFeatureWorkReader>().FeaturesWithTheirWork(keys));
            var forecasts = await services.GetRequiredService<IFeatureForecastContext>().OfFeatures(features, ForecastParts.Completion);
            var openToReader = await services.GetRequiredService<IUnitsOpenToReaderQuery>().AmongTheUnitsOf(caller.Principal, features, cancellationToken);
            var today = services.GetRequiredService<ILighthouseClock>().Today;

            return features.ToDictionary(feature => feature.Id, feature => (ItemForecastAnswer?)AnswerFor(feature, forecasts, openToReader, today));
        }

        // A listed row can be the stand-in for a parent that nothing holds. It is never stored, so it is added here
        // to be answered like any Feature without work.
        private static List<Feature> WithTheOneNothingHolds(IReadOnlyList<int> keys, IEnumerable<Feature> stored)
        {
            var standIn = Feature.NotTracked(null);

            return keys.Contains(standIn.Id) ? [.. stored, standIn] : [.. stored];
        }

        private static ItemForecastAnswer AnswerFor(Feature feature, FeatureForecastContext forecasts, UnitsOpenToReader openToReader, DateOnly today)
        {
            var forecast = forecasts.Forecasts[feature.Id];
            var outlook = ItemOutlook.Of(feature, forecast);
            var leafUnitsWithoutForecast = ItemOutlook.LeafUnitsWithoutForecastIn(outlook);
            var reasons = OutlookReason.Of(outlook, openToReader, Feature.LevelNumbersOf([feature]));
            // Dates built from the units that could be forecast would read as a forecast of the whole Feature.
            var dates = leafUnitsWithoutForecast.Count == 0
                ? ForecastDate.UsualPercentiles.Select(percentile => ItemForecastDate.Of(ForecastDate.Of(forecast.Completion(), percentile, today, forecasts.BlackoutPeriods)))
                : [];

            return new ItemForecastAnswer(
                [.. dates],
                openToReader.NamesOf(leafUnitsWithoutForecast),
                [.. reasons.Select(ItemOutlookReason.Of)]);
        }
    }
}
