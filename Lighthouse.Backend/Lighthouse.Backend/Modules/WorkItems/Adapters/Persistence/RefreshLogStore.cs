using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    public sealed class RefreshLogStore(LighthouseAppContext context) : IRefreshLogStore
    {
        public void Add(RefreshLog entry) => context.RefreshLogs.Add(entry);

        public void Remove(RefreshLog entry) => context.RefreshLogs.Remove(entry);

        public async Task Save() => await context.SaveChangesAsync();

        public IReadOnlyList<RefreshLog> GetAll() => [.. context.RefreshLogs];

        public IReadOnlyList<RefreshLog> HistoryOf(RefreshType type, int entityId)
            => [.. context.RefreshLogs
                .Where(entry => entry.Type == type && entry.EntityId == entityId)
                .OrderByDescending(entry => entry.ExecutedAt)
                .ThenByDescending(entry => entry.Id)];

        public IReadOnlyList<RefreshLog> AllOf(RefreshType type, int entityId)
            => [.. context.RefreshLogs.Where(entry => entry.Type == type && entry.EntityId == entityId)];
    }
}
