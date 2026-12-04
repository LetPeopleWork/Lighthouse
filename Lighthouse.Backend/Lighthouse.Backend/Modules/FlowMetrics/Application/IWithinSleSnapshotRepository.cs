using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IWithinSleSnapshotRepository
    {
        void Add(WithinSleSnapshot item);

        Task Save();

        IReadOnlyList<WithinSleSnapshot> GetSeries(int ownerId, OwnerType ownerType, int horizon, DateOnly? from, DateOnly? to);

        /// <summary>The snapshot an owner has for exactly this horizon and day, or null when none was taken. Two of them throw, as a lookup of one must.</summary>
        WithinSleSnapshot? GetOnDate(int ownerId, OwnerType ownerType, int horizon, DateOnly day);

        /// <summary>Removes and saves every row of one owner, and does nothing when it has none.</summary>
        Task RemoveAllOf(int ownerId, OwnerType ownerType);
    }
}
