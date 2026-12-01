using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class OrganisationStructureQuery(
        IOrganisationStructureStore structureStore,
        IConnectionMappingStore mappingStore,
        IUpgradeNoteSources noteSources,
        IUpgradeNoteDismissalStore dismissalStore) : IOrganisationStructureQuery
    {
        public async Task<StructureRead> Structure(CancellationToken cancellationToken)
        {
            var structure = await structureStore.Load(cancellationToken);
            if (structure is null)
            {
                return new StructureRead.NotMigrated();
            }

            return new StructureRead.Migrated(new OrganisationStructureView([.. structure.Levels
                .OrderBy(level => level.Ordinal)
                .Select(level => new LevelView(level.Id.Key, level.Ordinal, level.UnitName.Singular, level.UnitName.Plural, level.ItemName.Singular, level.ItemName.Plural))]));
        }

        public async Task<IReadOnlyList<ConnectionMappingView>> Mappings(CancellationToken cancellationToken)
        {
            var mappings = await mappingStore.All(cancellationToken);

            return [.. mappings.Select(mapping => new ConnectionMappingView(
                mapping.ConnectionId,
                mapping.MappedLevels.ToDictionary(level => level.Key, mapping.TypesOn, StringComparer.Ordinal),
                mapping.TypesOnBothLevels()))];
        }

        public async Task<UpgradeNotesView> UpgradeNotes(CancellationToken cancellationToken)
        {
            var structure = await structureStore.Load(cancellationToken);
            if (structure is null)
            {
                return new UpgradeNotesView([], []);
            }

            var connectionNames = await noteSources.ConnectionNames(cancellationToken);
            string NameOf(int connectionId) => connectionNames.GetValueOrDefault(connectionId, string.Empty);

            var unitsReadingNoTypes = await noteSources.UnitsReadingNoTypes(cancellationToken);
            var needsItemTypes = unitsReadingNoTypes.Select(unit => new NeedsItemTypesNote(unit.Level, unit.Id, unit.Name, NameOf(unit.ConnectionId)));

            var dismissed = await dismissalStore.All(cancellationToken);
            var mappings = await mappingStore.All(cancellationToken);
            var typesOnBothLevels = mappings.SelectMany(mapping => mapping.TypesOnBothLevelsIn(structure)
                .Where(type => !dismissed.Any(pair => pair.ConnectionId == mapping.ConnectionId && ItemTypeSpelling.AreSame(pair.Type, type)))
                .Select(type => new TypeOnBothLevelsNote(mapping.ConnectionId, NameOf(mapping.ConnectionId), type)));

            return new UpgradeNotesView(
                [.. needsItemTypes.OrderBy(note => note.ConnectionName, StringComparer.Ordinal).ThenBy(note => note.UnitName, StringComparer.Ordinal)],
                [.. typesOnBothLevels.OrderBy(note => note.ConnectionName, StringComparer.Ordinal).ThenBy(note => note.Type, StringComparer.Ordinal)]);
        }
    }
}
