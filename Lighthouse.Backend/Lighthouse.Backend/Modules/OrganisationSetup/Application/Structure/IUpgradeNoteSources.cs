using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The stored facts the upgrade notes are derived from, besides the levels, the mappings and the dismissals.</summary>
    public interface IUpgradeNoteSources
    {
        /// <summary>Every unit marked as reading no item types, on either level.</summary>
        Task<IReadOnlyList<UnitReadingNoTypes>> UnitsReadingNoTypes(CancellationToken cancellationToken);

        Task<IReadOnlyDictionary<int, string>> ConnectionNames(CancellationToken cancellationToken);

        /// <summary>One line per item the upgrade gave to another upper unit and per unit that lost it, by reference id, then loser.</summary>
        Task<IReadOnlyList<MovedItemNote>> MovedItems(CancellationToken cancellationToken);
    }
}
