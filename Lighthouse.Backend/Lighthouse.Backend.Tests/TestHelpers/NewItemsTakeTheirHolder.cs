using System.Runtime.CompilerServices;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Lets a host test store a Feature together with the upper units that claim it, as most fixtures do, without running
    /// the refresh that gives the Feature its holder: after a save that inserted claimed Features, each one is given to
    /// the lowest-numbered upper unit claiming it, as the upgrade does, through the one writer of the holder. Only
    /// Features inserted in that save are touched. A refresh stores a new Feature before it claims it, and an item an
    /// upper unit let go of is never inserted again, so what a refresh decides about holders stays its own.
    /// </summary>
    internal sealed class NewItemsTakeTheirHolder : SaveChangesInterceptor
    {
        public static readonly NewItemsTakeTheirHolder Instance = new();

        private readonly ConditionalWeakTable<DbContext, List<Feature>> insertedBySave = new();

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            RememberTheInsertedItems(eventData.Context!);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            RememberTheInsertedItems(eventData.Context!);
            return ValueTask.FromResult(result);
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            GiveTheInsertedItemsTheirHolder(eventData.Context!, CancellationToken.None).GetAwaiter().GetResult();
            return result;
        }

        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            await GiveTheInsertedItemsTheirHolder(eventData.Context!, cancellationToken);
            return result;
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData)
            => insertedBySave.Remove(eventData.Context!);

        public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
        {
            insertedBySave.Remove(eventData.Context!);
            return Task.CompletedTask;
        }

        private void RememberTheInsertedItems(DbContext context)
        {
            var inserted = context.ChangeTracker.Entries<Feature>()
                .Where(entry => entry.State == EntityState.Added)
                .Select(entry => entry.Entity)
                .ToList();

            insertedBySave.AddOrUpdate(context, inserted);
        }

        private async Task GiveTheInsertedItemsTheirHolder(DbContext context, CancellationToken cancellationToken)
        {
            if (!insertedBySave.TryGetValue(context, out var inserted))
            {
                return;
            }

            insertedBySave.Remove(context);
            if (inserted.Count == 0 || context is not LighthouseAppContext lighthouse)
            {
                return;
            }

            var ids = inserted.Select(item => item.Id).ToList();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(lighthouse, ids, cancellationToken);
        }
    }
}
