using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence
{
    public class BlockedCountSnapshotRepository(
        LighthouseAppContext context,
        ILogger<BlockedCountSnapshotRepository> logger)
        : RepositoryBase<BlockedCountSnapshot>(context, (lighthouseAppContext) => lighthouseAppContext.BlockedCountSnapshots, logger),
            IBlockedCountSnapshotRepository
    {
        public BlockedCountSnapshot? GetLatestAtOrBefore(int ownerId, OwnerType ownerType, DateOnly date)
        {
            return GetAllByPredicate(s => s.OwnerId == ownerId && s.OwnerType == ownerType && s.RecordedAt <= date)
                .OrderByDescending(s => s.RecordedAt)
                .FirstOrDefault();
        }

        public BlockedCountSnapshot? GetOnDate(int ownerId, OwnerType ownerType, DateOnly date)
        {
            return GetByPredicate(s => s.OwnerId == ownerId && s.OwnerType == ownerType && s.RecordedAt == date);
        }

        public IReadOnlyList<BlockedCountSnapshot> GetBetween(int ownerId, OwnerType ownerType, DateOnly start, DateOnly end)
        {
            return GetAllByPredicate(s => s.OwnerId == ownerId && s.OwnerType == ownerType
                                          && s.RecordedAt >= start && s.RecordedAt <= end)
                .OrderBy(s => s.RecordedAt)
                .ThenBy(s => s.Id)
                .ToList();
        }

        public bool HasSnapshotBefore(int ownerId, OwnerType ownerType, DateOnly day)
        {
            return GetAllByPredicate(s => s.OwnerId == ownerId && s.OwnerType == ownerType && s.RecordedAt < day)
                .Any();
        }

        public async Task RemoveAllOf(int ownerId, OwnerType ownerType)
        {
            foreach (var snapshot in GetAllByPredicate(s => s.OwnerId == ownerId && s.OwnerType == ownerType).ToList())
            {
                Remove(snapshot);
            }

            await Save();
        }
    }
}
