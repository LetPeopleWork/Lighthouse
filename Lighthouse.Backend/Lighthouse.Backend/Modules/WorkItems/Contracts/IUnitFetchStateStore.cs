using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>The fingerprint of what each unit's last completed refresh asked its tracker for.</summary>
    public interface IUnitFetchStateStore
    {
        /// <returns>Null when no refresh of the unit has completed yet.</returns>
        Task<string?> LastFetched(UnitId unit, CancellationToken cancellationToken);

        /// <summary>Records the fingerprint in the scope's unit of work; the scope's next save stores it.</summary>
        Task Record(UnitId unit, string fingerprint, CancellationToken cancellationToken);
    }
}
