using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IBlockedCountSnapshotRepository : IRepository<BlockedCountSnapshot>
    {
        BlockedCountSnapshot? GetLatestAtOrBefore(int ownerId, OwnerType ownerType, DateOnly date);

        /// <summary>The snapshot an owner has for exactly this day, or null when none was taken. Two of them throw, as a lookup of one must.</summary>
        BlockedCountSnapshot? GetOnDate(int ownerId, OwnerType ownerType, DateOnly date);

        /// <summary>The snapshots an owner has from <paramref name="start"/> to <paramref name="end"/>, both days included, oldest day first.</summary>
        IReadOnlyList<BlockedCountSnapshot> GetBetween(int ownerId, OwnerType ownerType, DateOnly start, DateOnly end);

        /// <summary>Removes and saves every row of one owner, and does nothing when it has none.</summary>
        Task RemoveAllOf(int ownerId, OwnerType ownerType);
    }
}
