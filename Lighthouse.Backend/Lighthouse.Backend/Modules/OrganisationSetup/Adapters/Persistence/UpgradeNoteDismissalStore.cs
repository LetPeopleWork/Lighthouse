using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class UpgradeNoteDismissalStore(LighthouseAppContext context) : IUpgradeNoteDismissalStore
    {
        public Task<bool> Dismiss(int connectionId, string type, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public async Task<IReadOnlyList<(int ConnectionId, string Type)>> All(CancellationToken cancellationToken)
        {
            var stored = await context.UpgradeNoteDismissals.AsNoTracking().ToListAsync(cancellationToken);

            return [.. stored.Select(dismissal => (dismissal.ConnectionId, dismissal.Type))];
        }
    }
}
