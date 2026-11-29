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
            => Resolved(unit, mappingStore.ForConnection, mappingStore.Stage, cancellationToken);

        public Task<UnitSaveOutcome.ItemTypeNotMapped?> Validate(WorkTrackingSystemOptionsOwner unit, CancellationToken cancellationToken)
            => Resolved(unit, mappingStore.Peek, (_, _) => Task.CompletedTask, cancellationToken);

        // A save and a check read the same list and get the same answer; only a save keeps a level it widened.
        private async Task<UnitSaveOutcome.ItemTypeNotMapped?> Resolved(
            WorkTrackingSystemOptionsOwner unit,
            Func<int, CancellationToken, Task<ConnectionMapping>> mappingOf,
            Func<ConnectionMapping, CancellationToken, Task> keepWidened,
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
                    await KeepWhenWidened(mapping, subset.Mapping, keepWidened, cancellationToken);
                    unit.ReadOnly(subset.Types, ConnectionMapping.NeedsItemTypes(connection.WorkTrackingSystem, subset.Types));
                    return null;
                default:
                    throw new InvalidOperationException($"Resolving the item types of {level.Key} {unit.Id} answered {resolved}, which no save knows how to take.");
            }
        }

        private static Task KeepWhenWidened(ConnectionMapping read, ConnectionMapping resolved, Func<ConnectionMapping, CancellationToken, Task> keepWidened, CancellationToken cancellationToken)
            => ReferenceEquals(read, resolved) ? Task.CompletedTask : keepWidened(resolved, cancellationToken);

        // The level is named as the organisation names its units, so the refusal reads in the person's own words.
        private async Task<string> UnitWordOf(LevelId level, CancellationToken cancellationToken)
        {
            var structure = await structureStore.Load(cancellationToken);
            return structure?.Levels.FirstOrDefault(candidate => candidate.Id == level)?.UnitName.Singular
                ?? (level == LevelId.Team ? nameof(Team) : nameof(Portfolio));
        }
    }
}
