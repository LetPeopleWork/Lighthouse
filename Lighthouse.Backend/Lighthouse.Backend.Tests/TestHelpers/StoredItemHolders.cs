using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A fixture that stores Features with their claims straight into the database skips the refresh that gives each one
    /// its holder. This gives every stored Feature nobody holds to the lowest-numbered upper unit that claims it, as the
    /// upgrade does, through the one writer of the holder.
    /// </summary>
    internal static class StoredItemHolders
    {
        public static Task GiveEachClaimedItemItsHolder(LighthouseAppContext context)
            => GiveItsHolder(context, context.Features, CancellationToken.None);

        public static Task GiveEachClaimedItemItsHolder(LighthouseAppContext context, IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken)
            => GiveItsHolder(context, context.Features.Where(item => itemIds.Contains(item.Id)), cancellationToken);

        private static async Task GiveItsHolder(LighthouseAppContext context, IQueryable<Feature> items, CancellationToken cancellationToken)
        {
            var store = new ItemHolderStore(context);
            var unheld = await items.AsNoTracking()
                .Where(item => item.HolderUnitId == null && item.UpperUnits.Any())
                .Select(item => new { item.Id, Lowest = item.UpperUnits.Min(upperUnit => upperUnit.Id) })
                .ToListAsync(cancellationToken);

            foreach (var item in unheld)
            {
                await store.TakeIfUnheld(item.Id, item.Lowest, cancellationToken);
            }
        }

        public static void GiveEachClaimedItemItsHolderNow(LighthouseAppContext context)
            => GiveEachClaimedItemItsHolder(context).GetAwaiter().GetResult();
    }
}
