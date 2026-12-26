using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class RefreshLogService(
        IRefreshLogStore store,
        IAppSettingService appSettingService,
        IUnitReader unitReader,
        ILogger<RefreshLogService> logger) : IRefreshLogService
    {
        public async Task LogRefreshAsync(RefreshLog entry)
        {
            store.Add(entry);
            await store.Save();

            var retentionCount = appSettingService.GetRefreshLogRetentionRuns();

            var history = store.HistoryOf(entry.Type, entry.EntityId);

            // Only a full download records findings, and cheap refreshes can follow it for longer than the
            // history is kept. Refresh History shows the newest row that recorded findings, so that row stays.
            var newestWithFindings = history.FirstOrDefault(r => r.Findings != null);

            var excess = history
                .Skip(retentionCount)
                .Where(r => r != newestWithFindings)
                .ToList();

            foreach (var old in excess)
            {
                store.Remove(old);
            }

            if (excess.Count > 0)
            {
                await store.Save();
            }
        }

        public IEnumerable<RefreshLog> GetRefreshLogs()
        {
            return store.GetAll().OrderByDescending(r => r.ExecutedAt);
        }

        public IEnumerable<RefreshHistoryEntry> GetRefreshHistory()
        {
            // A leaf unit and an upper unit can share a number, so a row finds its unit by kind and number.
            var levels = unitReader.AllUnitNamesAndCutoffs()
                .ToDictionary(unit => (unit.Unit.IsUpper, unit.Unit.Number), unit => unit.Unit.Level);

            // The stored level stops at the second one, so it only stands in for a unit that is gone.
            return GetRefreshLogs().Select(log => new RefreshHistoryEntry(
                log,
                levels.TryGetValue((log.Type != RefreshType.Team, log.EntityId), out var level)
                    ? level
                    : LevelId.FromNumber(log.LevelId ?? StoredUnitKind.LevelNumberOf(log.Type))))
                .ToList();
        }

        public async Task RemoveRefreshLogsForEntity(RefreshType type, int entityId)
        {
            var logsToRemove = store.AllOf(type, entityId);

            if (logsToRemove.Count == 0)
            {
                logger.LogDebug("No refresh logs found for {EntityType} {EntityId}", type, entityId);
                return;
            }

            foreach (var log in logsToRemove)
            {
                store.Remove(log);
            }

            await store.Save();

            logger.LogInformation("Removed {Count} refresh logs for {EntityType} {EntityId}", logsToRemove.Count, type, entityId);
        }

        public async Task RemoveOrphanedRefreshLogs()
        {
            var allLogs = store.GetAll();
            var units = unitReader.AllUnitNamesAndCutoffs();
            var existingTeamIds = new HashSet<int>(units.Where(unit => unit.Unit.IsTeam).Select(unit => unit.Unit.Number));
            var existingPortfolioIds = new HashSet<int>(units.Where(unit => unit.Unit.IsUpper).Select(unit => unit.Unit.Number));

            var orphans = allLogs.Where(log => log.Type switch
            {
                RefreshType.Team => !existingTeamIds.Contains(log.EntityId),
                RefreshType.Portfolio or RefreshType.Forecast => !existingPortfolioIds.Contains(log.EntityId),
                _ => false
            }).ToList();

            logger.LogDebug("Orphan reconciliation scanned {Total} refresh logs, found {OrphanCount} orphans", allLogs.Count, orphans.Count);

            if (orphans.Count == 0)
            {
                return;
            }

            foreach (var orphan in orphans)
            {
                store.Remove(orphan);
            }

            await store.Save();

            logger.LogInformation("Startup reconciliation removed {Count} orphaned refresh logs", orphans.Count);
        }
    }
}
