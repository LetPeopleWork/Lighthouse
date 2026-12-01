using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The stored facts the upgrade notes are derived from, besides the levels, the mappings and the dismissals.</summary>
    public interface IUpgradeNoteSources
    {
        /// <summary>Every unit marked as reading no item types, on either level, named with its connection.</summary>
        Task<IReadOnlyList<NeedsItemTypesNote>> UnitsReadingNoTypes(CancellationToken cancellationToken);

        Task<IReadOnlyDictionary<int, string>> ConnectionNames(CancellationToken cancellationToken);
    }
}
