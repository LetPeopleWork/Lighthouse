using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    public sealed class ManualFeatureOrder(LighthouseAppContext context) : IManualFeatureOrder
    {
        public async Task<TOutcome> Rearrange<TOutcome>(Func<IReadOnlyList<FeatureOrderKey>, (TOutcome Outcome, IReadOnlyList<int> Sequence)> arrange, CancellationToken cancellationToken)
        {
            // Postgres runs with a retrying execution strategy, which refuses a user-initiated transaction
            // unless the whole unit of work is handed to it. SQLite's default strategy just invokes it.
            var strategy = context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(() => RearrangeOnce(arrange, cancellationToken));
        }

        public async Task FillEmptyPlaces(Func<IReadOnlyList<FeatureOrderKey>, IReadOnlyList<int>> placing)
        {
            var orderKeys = await ReadOrderKeys(CancellationToken.None);
            var unplaced = placing(orderKeys);

            if (unplaced.Count == 0)
            {
                return;
            }

            // Re-read inside the write step and take only what is still unplaced. A rank written between
            // the projection above and here - by a move, or by a second admin flipping the switch at the
            // same moment - is somebody's chosen place and is never overwritten. Two seeds racing can
            // still land on the same number, which is harmless: duplicates keep a total order, because
            // the tie falls to Id.
            var features = await context.Features
                .Where(feature => unplaced.Contains(feature.Id) && feature.ManualRank == null)
                .ToDictionaryAsync(feature => feature.Id);

            if (features.Count == 0)
            {
                return;
            }

            var lastPlace = await context.Features.MaxAsync(feature => feature.ManualRank) ?? 0;

            foreach (var featureId in unplaced.Where(features.ContainsKey))
            {
                features[featureId].ManualRank = ++lastPlace;
            }

            await context.SaveChangesAsync();
        }

        private async Task<TOutcome> RearrangeOnce<TOutcome>(Func<IReadOnlyList<FeatureOrderKey>, (TOutcome Outcome, IReadOnlyList<int> Sequence)> arrange, CancellationToken cancellationToken)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            // Read inside the boundary: a move is defined against the places held now, not the ones the caller saw earlier.
            var orderKeys = await ReadOrderKeys(cancellationToken);
            var (outcome, sequence) = arrange(orderKeys);

            if (sequence.Count == 0)
            {
                return outcome;
            }

            await WriteThePlaces(sequence, orderKeys.ToDictionary(orderKey => orderKey.Id, orderKey => orderKey.ManualRank), cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return outcome;
        }

        // The same narrow projection the position map reads: going through the Feature repository would load
        // the whole Include graph - Portfolios, work, Teams, forecasts - and writing a place back over it
        // re-inserts the join rows between a Portfolio and its Teams.
        private async Task<List<FeatureOrderKey>> ReadOrderKeys(CancellationToken cancellationToken)
            => await context.Features
                .AsNoTracking()
                .Select(feature => new FeatureOrderKey(feature.Id, feature.Order, feature.ManualRank))
                .ToListAsync(cancellationToken);

        private async Task WriteThePlaces(IReadOnlyList<int> sequence, Dictionary<int, int?> placesHeld, CancellationToken cancellationToken)
        {
            // A set-based UPDATE per row, deliberately, rather than loading Features and saving them back.
            // Loading drags the navigation graph into the change tracker, and saving over that graph
            // re-inserts the join rows between a Portfolio and its Teams. It also cannot collide with
            // whatever the request already tracks.
            for (var index = 0; index < sequence.Count; index++)
            {
                var place = index + 1;
                var featureId = sequence[index];

                if (placesHeld[featureId] == place)
                {
                    continue;
                }

                await context.Features
                    .Where(feature => feature.Id == featureId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(feature => feature.ManualRank, place), cancellationToken);
            }
        }
    }
}
