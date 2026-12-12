using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>The only writer of the units' refresh state, one row per unit keyed by its level and number.</summary>
    public sealed class UnitFetchStateStore(LighthouseAppContext context) : IUnitFetchStateStore
    {
        public async Task<string?> LastFetched(UnitId unit, CancellationToken cancellationToken)
            => (await Held(unit, cancellationToken))?.Fingerprint;

        public async Task Record(UnitId unit, string fingerprint, CancellationToken cancellationToken)
        {
            if (await Held(unit, cancellationToken) is { } held)
            {
                held.Record(fingerprint);
                return;
            }

            States.Add(UnitFetchState.For(unit, fingerprint));
        }

        private DbSet<UnitFetchState> States => context.Set<UnitFetchState>();

        // A lookup by key finds a state recorded earlier in this unit of work too, before any save.
        private ValueTask<UnitFetchState?> Held(UnitId unit, CancellationToken cancellationToken)
            => States.FindAsync([unit.Level.Id, unit.Number], cancellationToken);
    }
}
