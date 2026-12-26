using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    public interface IRefreshLogService
    {
        Task LogRefreshAsync(RefreshLog entry);

        IEnumerable<RefreshLog> GetRefreshLogs();

        /// <summary>The refreshes, newest first, each with the level of its unit.</summary>
        IEnumerable<RefreshHistoryEntry> GetRefreshHistory();

        Task RemoveRefreshLogsForEntity(RefreshType type, int entityId);

        Task RemoveOrphanedRefreshLogs();
    }
}
