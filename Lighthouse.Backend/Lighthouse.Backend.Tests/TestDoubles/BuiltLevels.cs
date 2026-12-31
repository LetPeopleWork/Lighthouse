using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>The structure query of an installation that holds exactly these levels, given from the leaf level up whatever their numbers are.</summary>
    public sealed class BuiltLevels(params LevelId[] fromTheLeafUp) : IOrganisationStructureQuery
    {
        /// <summary>The levels from the leaf level, number 1, up to this one, numbered in the order of their places.</summary>
        public static BuiltLevels UpTo(int topLevel) => new([.. Enumerable.Range(1, topLevel).Select(LevelId.FromNumber)]);

        public StructureRead Read { get; } = new StructureRead.Migrated(new OrganisationStructureView(
            [.. fromTheLeafUp.Select((level, index) => new LevelView(level, index + 1, $"Unit {level.ToNumber()}", $"Units {level.ToNumber()}", $"Item {level.ToNumber()}", $"Items {level.ToNumber()}"))]));

        public Task<StructureRead> Structure(CancellationToken cancellationToken) => Task.FromResult(Read);

        public Task<IReadOnlyList<ConnectionMappingView>> Mappings(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ConnectionMappingView>>([]);

        public Task<UpgradeNotesView> UpgradeNotes(CancellationToken cancellationToken) => Task.FromResult(new UpgradeNotesView([], [], []));

        public Task<IReadOnlyList<LevelMappedOn>> ConnectionsMappingEachLevel(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<LevelMappedOn>>([]);
    }
}
