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
        private readonly List<RowsBeingReplaced> beingReplaced = [];

        public async Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
        {
            if (itemIds.Count == 0)
            {
                return new Dictionary<int, ItemForecast>();
            }

            var completionRows = (await CompletionRowsOf(itemIds, WithHistograms(parts)).ToListAsync()).ToLookup(row => row.FeatureId);
            var startRows = (StartRowsOf(itemIds, parts) is { } startQuery ? await startQuery.ToListAsync() : []).ToLookup(row => row.FeatureId);

            return itemIds.Distinct().ToDictionary(
                id => id,
                id => new ItemForecast(id, [.. completionRows[id]], [.. startRows[id]]));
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

        // The histograms go with their rows through the database's cascade.
        public async Task DropCompletionRowsOf(IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken)
        {
            if (itemIds.Count == 0)
            {
                return;
            }

            await context.Set<WhenForecast>().Where(row => itemIds.Contains(row.FeatureId)).ExecuteDeleteAsync(cancellationToken);
        }

        // Loaded without their histograms, as the round always loaded them: a dropped row takes its
        // histogram with it through the database's cascade.
        public async Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsToReplace(IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken)
        {
            if (itemIds.Count == 0)
            {
                return new Dictionary<int, ItemForecast>();
            }

            var completionRows = (await context.Set<WhenForecast>().AsTracking().Where(row => itemIds.Contains(row.FeatureId)).ToListAsync(cancellationToken)).ToLookup(row => row.FeatureId);
            var startRows = (await context.Set<StartForecast>().AsTracking().Where(row => itemIds.Contains(row.FeatureId)).ToListAsync(cancellationToken)).ToLookup(row => row.FeatureId);

            var forecasts = new Dictionary<int, ItemForecast>();

            foreach (var id in itemIds.Distinct())
            {
                var rows = new RowsBeingReplaced([.. completionRows[id]], [.. startRows[id]]);
                beingReplaced.Add(rows);
                forecasts[id] = new ItemForecast(id, rows.Completion, rows.Starts);
            }

            return forecasts;
        }

        public async Task SaveReplaced(CancellationToken cancellationToken)
        {
            foreach (var rows in beingReplaced)
            {
                rows.HandTheChangesTo(context);
            }

            beingReplaced.Clear();
            await context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// The lists an ItemForecast was built over, beside the rows they held when they were read, so the
        /// rows a replacement dropped are deleted and the ones it added are inserted.
        /// </summary>
        private sealed class RowsBeingReplaced(List<WhenForecast> completion, List<StartForecast> starts)
        {
            private readonly List<WhenForecast> storedCompletion = [.. completion];

            private readonly List<StartForecast> storedStarts = [.. starts];

            public List<WhenForecast> Completion { get; } = completion;

            public List<StartForecast> Starts { get; } = starts;

            public void HandTheChangesTo(LighthouseAppContext context)
            {
                HandTheChangesTo(context, storedCompletion, Completion);
                HandTheChangesTo(context, storedStarts, Starts);
            }

            private static void HandTheChangesTo<TRow>(LighthouseAppContext context, List<TRow> stored, List<TRow> current) where TRow : class
            {
                context.RemoveRange(stored.Where(row => !current.Exists(kept => ReferenceEquals(kept, row))));
                context.AddRange(current.Where(row => !stored.Exists(held => ReferenceEquals(held, row))));
            }
        }

        private static bool WithHistograms(ForecastParts parts)
            => parts is ForecastParts.CompletionAndStarts or ForecastParts.CompletionAndItemStart or ForecastParts.Completion;

        private IQueryable<WhenForecast> CompletionRowsOf(IReadOnlyCollection<int> itemIds, bool withHistograms)
        {
            var rows = context.Set<WhenForecast>().AsNoTrackingWithIdentityResolution().Where(row => itemIds.Contains(row.FeatureId));

            return withHistograms ? rows.Include(row => row.SimulationResults) : rows;
        }

        // A choice that loads no start row sends no query for them, as the reads it replaces included none.
        private IQueryable<StartForecast>? StartRowsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
        {
            var rows = context.Set<StartForecast>().AsNoTrackingWithIdentityResolution().Where(row => itemIds.Contains(row.FeatureId));

            return parts switch
            {
                ForecastParts.CompletionAndStarts => rows.Include(row => row.SimulationResults),
                ForecastParts.CompletionAndItemStart => rows.Where(row => row.TeamId == null).Include(row => row.SimulationResults),
                ForecastParts.Completion or ForecastParts.CompletionWithoutHistograms => null,
                _ => throw new ArgumentOutOfRangeException(nameof(parts), parts, "No such choice of forecast parts. Use one of the ForecastParts values."),
            };
        }
    }
}
