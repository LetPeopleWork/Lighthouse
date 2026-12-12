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

        private async Task<UnitFetchState?> Held(UnitId unit, CancellationToken cancellationToken)
            => States.Local.FirstOrDefault(state => state.LevelId == unit.Level.Id && state.UnitNumber == unit.Number)
               ?? await States.SingleOrDefaultAsync(state => state.LevelId == unit.Level.Id && state.UnitNumber == unit.Number, cancellationToken);
    }
}
