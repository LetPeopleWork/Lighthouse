using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// The only writer of an item's holder. Each change is one conditional update, so two upper units refreshing at once
    /// cannot both take an item, and a unit can only let go of an item it holds.
    /// </summary>
    public class ItemHolderStore(LighthouseAppContext context) : IItemHolders
    {
        // An upper unit can sit on any level above the leaf units, so the holder is named by the level its unit sits on.
        private const string HolderLevel = "HolderLevelId";

        public async Task<bool> TakeIfUnheld(int itemId, int upperUnitId, CancellationToken cancellationToken)
        {
            var taken = await context.Features
                .Where(item => item.Id == itemId && item.HolderUnitId == null)
                .ExecuteUpdateAsync(
                    item => item
                        .SetProperty(each => each.HolderUnitId, upperUnitId)
                        .SetProperty(each => EF.Property<int?>(each, HolderLevel), each => context.Portfolios.Where(unit => unit.Id == upperUnitId).Select(unit => (int?)unit.LevelId).FirstOrDefault()),
                    cancellationToken);

            if (taken == 1)
            {
                MirrorOnTheLoadedItem(itemId, upperUnitId);
                await MirrorTheHolderLevelOnTheLoadedItem(itemId, cancellationToken);
                return true;
            }

            return await context.Features.AnyAsync(item => item.Id == itemId && item.HolderUnitId == upperUnitId, cancellationToken);
        }

        public async Task<bool> Release(int itemId, int upperUnitId, CancellationToken cancellationToken)
        {
            var released = await context.Features
                .Where(item => item.Id == itemId && item.HolderUnitId == upperUnitId)
                .ExecuteUpdateAsync(item => item.SetProperty(each => each.HolderUnitId, (int?)null), cancellationToken) == 1;
            if (released)
            {
                MirrorOnTheLoadedItem(itemId, null);
            }

            return released;
        }

        // The update goes past the change tracker. An item this context already loaded is told the new holder as its
        // stored value, so it answers truthfully and a later save of it neither writes nor undoes the holder.
        private void MirrorOnTheLoadedItem(int itemId, int? holder)
        {
            if (context.Features.Local.FirstOrDefault(item => item.Id == itemId) is { } loaded)
            {
                var property = context.Entry(loaded).Property(item => item.HolderUnitId);
                property.CurrentValue = holder;
                property.OriginalValue = holder;
            }
        }

        private async Task MirrorTheHolderLevelOnTheLoadedItem(int itemId, CancellationToken cancellationToken)
        {
            if (context.Features.Local.FirstOrDefault(item => item.Id == itemId) is not { } loaded)
            {
                return;
            }

            var level = await context.Features.Where(item => item.Id == itemId).Select(item => EF.Property<int?>(item, HolderLevel)).SingleAsync(cancellationToken);
            var property = context.Entry(loaded).Property<int?>(HolderLevel);
            property.CurrentValue = level;
            property.OriginalValue = level;
        }
    }
}
