using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class OrganisationStructureQuery(
        IOrganisationStructureStore structureStore,
        IConnectionMappingStore mappingStore,
        IUpgradeNoteSources noteSources,
        IUpgradeNoteDismissalStore dismissalStore,
        ILevelUnitCount unitCount) : IOrganisationStructureQuery
    {
        public async Task<StructureRead> Structure(CancellationToken cancellationToken)
        {
            var structure = await structureStore.Load(cancellationToken);
            if (structure is null)
            {
                return new StructureRead.NotMigrated(Count: unitCount.UnitsOn);
            }

            var levels = new List<LevelView>();
            foreach (var level in structure.Levels)
            {
                var units = await unitCount.UnitsOn(level.Id, cancellationToken);
                levels.Add(ViewOf(level) with { UnitCount = units });
            }

            return new StructureRead.Migrated(new OrganisationStructureView(levels));
        }

        /// <summary>The level as callers outside the structure see it, its place asked through its position.</summary>
        public static LevelView ViewOf(Level level)
            => new(level.Id, level.Ordinal, level.UnitName.Singular, level.UnitName.Plural, level.ItemName.Singular, level.ItemName.Plural);

        public async Task<IReadOnlyList<ConnectionMappingView>> Mappings(CancellationToken cancellationToken)
        {
            var mappings = await mappingStore.All(cancellationToken);

            return [.. mappings.Select(mapping => new ConnectionMappingView(
                mapping.ConnectionId,
                mapping.MappedLevels.ToDictionary(level => level.ToString(), mapping.TypesOn, StringComparer.Ordinal),
                mapping.TypesOnBothLevels()))];
        }

        public async Task<UpgradeNotesView> UpgradeNotes(CancellationToken cancellationToken)
        {
            var structure = await structureStore.Load(cancellationToken);
            if (structure is null)
            {
                return new UpgradeNotesView([], [], []);
            }

            var connectionNames = await noteSources.ConnectionNames(cancellationToken);

            var unitsReadingNoTypes = await noteSources.UnitsReadingNoTypes(cancellationToken);
            var needsItemTypes = unitsReadingNoTypes.Select(unit => new NeedsItemTypesNote(unit.Level, unit.Id, unit.Name, connectionNames.GetValueOrDefault(unit.ConnectionId)));

            var dismissed = await dismissalStore.All(cancellationToken);
            var mappings = await mappingStore.All(cancellationToken);
            // A connection that no longer exists cannot be opened to fix its mapping, so its type lines are not shown.
            var typesOnBothLevels = mappings
                .Where(mapping => connectionNames.ContainsKey(mapping.ConnectionId))
                .SelectMany(mapping => mapping.TypesOnBothLevelsIn(structure)
                    .Where(type => !dismissed.Any(pair => pair.ConnectionId == mapping.ConnectionId && ItemTypeSpelling.AreSame(pair.Type, type)))
                    .Select(type => new TypeOnBothLevelsNote(mapping.ConnectionId, connectionNames[mapping.ConnectionId], type)));

            return new UpgradeNotesView(
                [.. needsItemTypes.OrderBy(note => note.ConnectionName, StringComparer.Ordinal).ThenBy(note => note.UnitName, StringComparer.Ordinal)],
                [.. typesOnBothLevels.OrderBy(note => note.ConnectionName, StringComparer.Ordinal).ThenBy(note => note.Type, StringComparer.Ordinal)],
                await noteSources.MovedItems(cancellationToken));
        }
    }
}
