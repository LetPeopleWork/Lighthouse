using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IBlockedCountSnapshotRepository : IRepository<BlockedCountSnapshot>
    {
        BlockedCountSnapshot? GetLatestAtOrBefore(int ownerId, OwnerType ownerType, DateOnly date);

        /// <summary>Removes and saves every row of one owner, and does nothing when it has none.</summary>
        Task RemoveAllOf(int ownerId, OwnerType ownerType);
    }
}
