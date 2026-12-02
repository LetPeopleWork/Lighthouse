using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public sealed class UnitItemTypes(
        IConnectionMappingStore mappingStore,
        IRepository<WorkTrackingSystemConnection> connectionRepository,
        IOrganisationStructureStore structureStore) : IUnitItemTypes
    {
        public Task<UnitSaveOutcome.ItemTypeNotMapped?> NarrowToItsLevel(WorkTrackingSystemOptionsOwner unit, CancellationToken cancellationToken)
            => Resolved(unit, mappingStore.ForConnection, KeepOrConfirm, cancellationToken);

        public Task<UnitSaveOutcome.ItemTypeNotMapped?> Validate(WorkTrackingSystemOptionsOwner unit, CancellationToken cancellationToken)
            => Resolved(unit, mappingStore.Peek, (_, _, _, _) => Task.CompletedTask, cancellationToken);

        // A save and a check read the same list and get the same answer; only a save keeps a level it widened, or
        // confirms the level it read is still the same when it commits.
        private async Task<UnitSaveOutcome.ItemTypeNotMapped?> Resolved(
            WorkTrackingSystemOptionsOwner unit,
            Func<int, CancellationToken, Task<ConnectionMapping>> mappingOf,
            Func<ConnectionMapping, ConnectionMapping, LevelId, CancellationToken, Task> keepOrConfirm,
            CancellationToken cancellationToken)
        {
            // An unknown connection is refused by the settings checks before any save; there is no list to narrow to.
            var connection = connectionRepository.GetById(unit.WorkTrackingSystemConnectionId);
            if (connection is null)
            {
                return null;
            }

            var level = LevelId.Of(unit);
            var mapping = await mappingOf(connection.Id, cancellationToken);

            var resolved = mapping.Resolve(level, unit.WorkItemTypes);
            switch (resolved)
            {
                case ResolveOutcome.TypeNotMapped refused:
                    return new UnitSaveOutcome.ItemTypeNotMapped(refused.Type, await UnitWordOf(level, cancellationToken), connection.Name);
                case ResolveOutcome.MappedSubset subset:
                    await keepOrConfirm(mapping, subset.Mapping, level, cancellationToken);
                    unit.ReadOnly(subset.Types, ConnectionMapping.NeedsItemTypes(connection.WorkTrackingSystem, subset.Types));
                    return null;
                default:
                    throw new InvalidOperationException($"Resolving the item types of {level.Key} {unit.Id} answered {resolved}, which no save knows how to take.");
            }
        }

        // A save that read a list an admin edit changed before it committed would keep a type the level no longer
        // lists, so the save confirms the row it read; a widened row is written conditionally anyway.
        private Task KeepOrConfirm(ConnectionMapping read, ConnectionMapping resolved, LevelId level, CancellationToken cancellationToken)
            => ReferenceEquals(read, resolved)
                ? mappingStore.ConfirmUnchanged(read.ConnectionId, level, cancellationToken)
                : mappingStore.Stage(resolved, cancellationToken);

        // The level is named as the organisation names its units, so the refusal reads in the person's own words.
        private async Task<string> UnitWordOf(LevelId level, CancellationToken cancellationToken)
        {
            var structure = await structureStore.Load(cancellationToken);
            return structure?.Levels.FirstOrDefault(candidate => candidate.Id == level)?.UnitName.Singular
                ?? (level == LevelId.Team ? nameof(Team) : nameof(Portfolio));
        }
    }
}
