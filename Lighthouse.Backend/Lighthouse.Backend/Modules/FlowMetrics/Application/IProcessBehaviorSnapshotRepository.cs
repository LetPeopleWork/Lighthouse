using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IProcessBehaviorSnapshotRepository : IRepository<ProcessBehaviorSnapshot>
    {
        /// <summary>
        /// Serves the persisted natural-process-limit series for one owner and metric family, ordered by
        /// RecordedAt. <paramref name="from"/> and <paramref name="to"/> are an optional window on
        /// RecordedAt, inclusive at both ends; either may be omitted independently, and omitting both
        /// returns the full history. The bounds are composed onto the query so the database applies them.
        /// </summary>
        IReadOnlyList<ProcessBehaviorSnapshot> GetSeries(int ownerId, OwnerType ownerType, ProcessBehaviorMetricType metricType, DateOnly? from, DateOnly? to);

        /// <summary>The snapshot an owner has for exactly this metric family and day, or null when none was taken. Two of them throw, as a lookup of one must.</summary>
        ProcessBehaviorSnapshot? GetOnDate(int ownerId, OwnerType ownerType, ProcessBehaviorMetricType metricType, DateOnly day);

        /// <summary>Whether an owner has any snapshot of this metric family taken on a day before <paramref name="day"/>. Any number of them answers true; the database stops at the first.</summary>
        bool HasSnapshotBefore(int ownerId, OwnerType ownerType, ProcessBehaviorMetricType metricType, DateOnly day);

        /// <summary>Removes and saves every row of one owner, and does nothing when it has none.</summary>
        Task RemoveAllOf(int ownerId, OwnerType ownerType);
    }
}
