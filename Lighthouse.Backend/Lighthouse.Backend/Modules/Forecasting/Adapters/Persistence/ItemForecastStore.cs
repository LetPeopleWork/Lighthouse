using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>Owns the completion rows and start rows of every item, and reads and writes them by the item's id.</summary>
    public sealed class ItemForecastStore(LighthouseAppContext context) : IItemForecastReader, IItemForecastStore
    {
        public async Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
        {
            if (itemIds.Count == 0)
            {
                return new Dictionary<int, ItemForecast>();
            }

            var completionRows = await CompletionRowsOf(itemIds, WithHistograms(parts)).ToListAsync();
            var startRows = StartRowsOf(itemIds, parts) is { } startQuery ? await startQuery.ToListAsync() : [];

            return itemIds.Distinct().ToDictionary(
                id => id,
                id => new ItemForecast(
                    id,
                    [.. completionRows.Where(row => row.FeatureId == id)],
                    [.. startRows.Where(row => row.FeatureId == id)]));
        }

        public async Task ConfirmForecastsAsOf(IReadOnlyCollection<int> itemIds, DateTime confirmedAt, CancellationToken cancellationToken)
        {
            await context.Set<WhenForecast>()
                .Where(forecast => itemIds.Contains(forecast.FeatureId) && forecast.CreationTime < confirmedAt)
                .ExecuteUpdateAsync(setters => setters.SetProperty(forecast => forecast.CreationTime, confirmedAt), cancellationToken);

            await context.Set<StartForecast>()
                .Where(forecast => itemIds.Contains(forecast.FeatureId) && forecast.CreationTime < confirmedAt)
                .ExecuteUpdateAsync(setters => setters.SetProperty(forecast => forecast.CreationTime, confirmedAt), cancellationToken);
        }

        private static bool WithHistograms(ForecastParts parts)
            => parts is ForecastParts.CompletionAndStarts or ForecastParts.CompletionAndItemStart or ForecastParts.Completion;

        private IQueryable<WhenForecast> CompletionRowsOf(IReadOnlyCollection<int> itemIds, bool withHistograms)
        {
            var rows = context.Set<WhenForecast>().AsNoTracking().Where(row => itemIds.Contains(row.FeatureId));

            return withHistograms ? rows.Include(row => row.SimulationResults) : rows;
        }

        // A choice that loads no start row sends no query for them, as the reads it replaces included none.
        private IQueryable<StartForecast>? StartRowsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
        {
            var rows = context.Set<StartForecast>().AsNoTracking().Where(row => itemIds.Contains(row.FeatureId));

            return parts switch
            {
                ForecastParts.CompletionAndStarts => rows.Include(row => row.SimulationResults),
                ForecastParts.CompletionAndItemStart => rows.Where(row => row.TeamId == null).Include(row => row.SimulationResults),
                ForecastParts.CompletionAndStartsWithoutHistograms => rows,
                ForecastParts.Completion or ForecastParts.CompletionWithoutHistograms => null,
                _ => throw new ArgumentOutOfRangeException(nameof(parts), parts, "No such choice of forecast parts. Use one of the ForecastParts values."),
            };
        }
    }
}
