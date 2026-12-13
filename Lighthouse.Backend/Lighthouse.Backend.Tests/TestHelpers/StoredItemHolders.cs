using Lighthouse.Backend.Data;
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
        public static async Task GiveEachClaimedItemItsHolder(LighthouseAppContext context)
        {
            var store = new ItemHolderStore(context);
            var unheld = await context.Features.AsNoTracking()
                .Where(item => item.HolderUnitId == null && item.Portfolios.Any())
                .Select(item => new { item.Id, Lowest = item.Portfolios.Min(upperUnit => upperUnit.Id) })
                .ToListAsync();

            foreach (var item in unheld)
            {
                await store.TakeIfUnheld(item.Id, item.Lowest, CancellationToken.None);
            }
        }

        public static void GiveEachClaimedItemItsHolderNow(LighthouseAppContext context)
            => GiveEachClaimedItemItsHolder(context).GetAwaiter().GetResult();
    }
}
