using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Platform.Host;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class UpgradeNoteDismissalStore(LighthouseAppContext context, ILighthouseClock clock) : IUpgradeNoteDismissalStore
    {
        public async Task<bool> Dismiss(int connectionId, string type, CancellationToken cancellationToken)
        {
            var normalizedType = ItemTypeSpelling.KeyOf(type);
            if (await IsDismissed(connectionId, normalizedType, cancellationToken))
            {
                return false;
            }

            var dismissal = new UpgradeNoteDismissalRecord
            {
                ConnectionId = connectionId,
                Type = type,
                NormalizedType = normalizedType,
                DismissedAt = clock.Now.UtcDateTime,
            };
            context.UpgradeNoteDismissals.Add(dismissal);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                // Two admins dismissing the same line at once: the unique index refuses the second row, whose pair
                // is then dismissed already.
                context.Entry(dismissal).State = EntityState.Detached;
                if (await IsDismissed(connectionId, normalizedType, cancellationToken))
                {
                    return false;
                }

                throw;
            }
        }

        public async Task<IReadOnlyList<(int ConnectionId, string Type)>> All(CancellationToken cancellationToken)
        {
            var stored = await context.UpgradeNoteDismissals.AsNoTracking().ToListAsync(cancellationToken);

            return [.. stored.Select(dismissal => (dismissal.ConnectionId, dismissal.Type))];
        }

        private Task<bool> IsDismissed(int connectionId, string normalizedType, CancellationToken cancellationToken)
            => context.UpgradeNoteDismissals.AnyAsync(
                dismissal => dismissal.ConnectionId == connectionId && dismissal.NormalizedType == normalizedType,
                cancellationToken);
    }
}
