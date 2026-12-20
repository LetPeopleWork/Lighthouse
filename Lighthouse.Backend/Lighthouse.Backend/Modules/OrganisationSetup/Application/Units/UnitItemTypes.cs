using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public sealed class UnitItemTypes(
        IConnectionMappingStore mappingStore,
        IConnectionReader connections,
        IOrganisationStructureStore structureStore) : IUnitItemTypes
    {
        public Task<UnitSaveOutcome?> NarrowToItsLevel(Unit unit, CancellationToken cancellationToken)
            => Resolved(unit, mappingStore.ForConnection, KeepOrConfirm, cancellationToken);

        public Task<UnitSaveOutcome?> Validate(Unit unit, CancellationToken cancellationToken)
            => Resolved(unit, mappingStore.Peek, (_, _, _, _) => Task.CompletedTask, cancellationToken);

        // A save and a check read the same list and get the same answer; only a save keeps a level it widened, or
        // confirms the level it read is still the same when it commits.
        private async Task<UnitSaveOutcome?> Resolved(
            Unit unit,
            Func<int, CancellationToken, Task<ConnectionMapping>> mappingOf,
            Func<ConnectionMapping, ConnectionMapping, LevelId, CancellationToken, Task> keepOrConfirm,
            CancellationToken cancellationToken)
        {
            // An unknown connection is refused by the settings checks before any save; there is no list to narrow to.
            var connection = connections.Find(unit.WorkTrackingSystemConnectionId);
            if (connection is null)
            {
                return null;
            }

            var level = LevelId.Of(unit);

            // A level the connection's tracker cannot fill has no list to read, so it is refused before any list is looked at.
            // A level that is no longer held is refused by the create and the save themselves.
            var structure = await structureStore.Load(cancellationToken);
            var reach = LevelsInReach.Of(structure, connection.WorkTrackingSystem);
            if (reach.Holds(level) && !reach.Fills(level))
            {
                return new UnitSaveOutcome.LevelNotFilledByConnection(connection.WorkTrackingSystem, connection.Name, UnitWordOf(structure, level), reach.HighestLevel);
            }

            var mapping = await mappingOf(connection.Id, cancellationToken);

            var resolved = mapping.Resolve(level, unit.WorkItemTypes);
            switch (resolved)
            {
                case ResolveOutcome.TypeNotMapped refused:
                    return new UnitSaveOutcome.ItemTypeNotMapped(refused.Type, UnitWordOf(structure, level), connection.Name);
                case ResolveOutcome.MappedSubset subset:
                    await keepOrConfirm(mapping, subset.Mapping, level, cancellationToken);
                    unit.ReadOnly(subset.Types, ConnectionMapping.NeedsItemTypes(connection.WorkTrackingSystem, subset.Types));
                    return null;
                default:
                    throw new InvalidOperationException($"Resolving the item types of {level} {unit.Id} answered {resolved}, which no save knows how to take.");
            }
        }

        // A save that read a list an admin edit changed before it committed would keep a type the level no longer
        // lists, so the save confirms the row it read; a widened row is written conditionally anyway.
        private Task KeepOrConfirm(ConnectionMapping read, ConnectionMapping resolved, LevelId level, CancellationToken cancellationToken)
            => ReferenceEquals(read, resolved)
                ? mappingStore.ConfirmUnchanged(read.ConnectionId, level, cancellationToken)
                : mappingStore.Stage(resolved, cancellationToken);

        // The level is named as the organisation names its units, so the refusal reads in the person's own words;
        // a level the structure does not hold yet has no word of its own.
        private const string UnitWithoutWord = "unit";

        private static string UnitWordOf(OrganisationStructure? structure, LevelId level)
            => LevelsInReach.HeldOrBeforeTheUpgrade(structure).Levels.FirstOrDefault(candidate => candidate.Id == level)?.UnitName.Singular ?? UnitWithoutWord;
    }
}
