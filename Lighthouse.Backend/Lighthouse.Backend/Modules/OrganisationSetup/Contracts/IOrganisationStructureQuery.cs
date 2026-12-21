namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public interface IOrganisationStructureQuery
    {
        Task<StructureRead> Structure(CancellationToken cancellationToken);

        Task<IReadOnlyList<ConnectionMappingView>> Mappings(CancellationToken cancellationToken);

        Task<UpgradeNotesView> UpgradeNotes(CancellationToken cancellationToken);

        /// <summary>Every held level with the connections that map it; before the levels are built, none.</summary>
        Task<IReadOnlyList<LevelMappedOn>> ConnectionsMappingEachLevel(CancellationToken cancellationToken);
    }
}
