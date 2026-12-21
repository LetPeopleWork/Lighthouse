using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>The structure query of an installation whose levels were never built, as a test that does not care about levels registers it.</summary>
    public sealed class StructureNotBuilt : IOrganisationStructureQuery
    {
        public Task<StructureRead> Structure(CancellationToken cancellationToken) => Task.FromResult<StructureRead>(new StructureRead.NotMigrated());

        public Task<IReadOnlyList<ConnectionMappingView>> Mappings(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ConnectionMappingView>>([]);

        public Task<UpgradeNotesView> UpgradeNotes(CancellationToken cancellationToken) => Task.FromResult(new UpgradeNotesView([], [], []));

        public Task<IReadOnlyList<LevelMappedOn>> ConnectionsMappingEachLevel(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<LevelMappedOn>>([]);
    }
}
