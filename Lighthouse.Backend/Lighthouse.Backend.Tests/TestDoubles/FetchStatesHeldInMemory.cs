using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>The units' refresh state held in a dictionary, for a refresh driven without a database.</summary>
    public sealed class FetchStatesHeldInMemory : IUnitFetchStateStore
    {
        private readonly Dictionary<UnitId, string> held = [];

        /// <returns>Null when no refresh of the unit has completed.</returns>
        public string? Of(Unit unit) => held.GetValueOrDefault(IdOf(unit));

        public void Hold(Unit unit, string? fingerprint)
        {
            if (fingerprint is null)
            {
                held.Remove(IdOf(unit));
            }
            else
            {
                held[IdOf(unit)] = fingerprint;
            }
        }

        public Task<string?> LastFetched(UnitId unit, CancellationToken cancellationToken)
            => Task.FromResult(held.GetValueOrDefault(unit));

        public Task Record(UnitId unit, string fingerprint, CancellationToken cancellationToken)
        {
            held[unit] = fingerprint;
            return Task.CompletedTask;
        }

        private static UnitId IdOf(Unit unit) => unit is Team ? UnitId.ForTeam(unit.Id) : UnitId.ForPortfolio(unit.Id);
    }
}
