using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>
    /// A System Admin's edits of one connection's mapping. Every write is decided on the version the admin read: it
    /// first takes the level row it changes while that row still carries the version, and a removal then narrows
    /// exactly the units the admin was shown, all in one transaction.
    /// </summary>
    public sealed class ConnectionMappingAdministrationService(
        IConnectionMappingStore mappingStore,
        IRepository<WorkTrackingSystemConnection> connectionRepository,
        IOrganisationStructureStore structureStore,
        IUnitReader unitReader,
        IUnitStore unitStore,
        IDomainEventDispatcher domainEventDispatcher) : IConnectionMappingAdministration
    {
        public async Task<MappingRead> Read(int connectionId)
        {
            var connection = connectionRepository.GetById(connectionId);
            if (connection is null)
            {
                return new MappingRead.ConnectionNotFound();
            }

            var read = await mappingStore.LoadForChange(connectionId, CancellationToken.None);
            var structure = await structureStore.Load(CancellationToken.None);
            var onBothLevels = structure is null ? read.Mapping.TypesOnBothLevels() : read.Mapping.TypesOnBothLevelsIn(structure);
            var levels = LevelsHeldBy(structure)
                .Select(level => new MappedLevel(
                    level.Key,
                    UnitCountOn(level, connectionId),
                    [.. read.Mapping.TypesOn(level).Select(type => new MappedType(type, onBothLevels.Contains(type, ItemTypeSpelling.Comparer)))]))
                .ToList();

            return new MappingRead.Found(new ConnectionMappingDetail(connectionId, ConnectionMapping.UsesItemTypes(connection.WorkTrackingSystem), read.Version, levels));
        }

        public async Task<ReadersRead> ReadersOf(int connectionId, string level, string type)
        {
            if (connectionRepository.GetById(connectionId) is null)
            {
                return new ReadersRead.ConnectionNotFound();
            }

            var levelId = new LevelId(level);
            if (!await Holds(levelId))
            {
                return new ReadersRead.LevelNotFound();
            }

            if (ItemTypeName.From(type) is not ItemTypeNameOutcome.Named named)
            {
                return new ReadersRead.Found([]);
            }

            var read = await mappingStore.LoadForChange(connectionId, CancellationToken.None);
            if (read.Mapping.Remove(levelId, named.Name) is not MappingEditOutcome.Changed changed)
            {
                return new ReadersRead.Found([]);
            }

            return new ReadersRead.Found([.. NarrowingsBy(changed.Mapping, levelId).Where(each => each.StopsReadingAType).Select(each => new UnitReading(each.Id, each.Unit.Name))]);
        }

        public async Task<MappingWriteOutcome> Add(int connectionId, string level, string type, string version)
        {
            var levelId = new LevelId(level);
            if (await RefusalOf(connectionId, levelId) is { } refused)
            {
                return refused;
            }

            if (ItemTypeName.From(type) is not ItemTypeNameOutcome.Named named)
            {
                return new MappingWriteOutcome.TypeMissing();
            }

            var read = await mappingStore.LoadForChange(connectionId, CancellationToken.None);
            return read.Mapping.Add(levelId, named.Name) switch
            {
                MappingEditOutcome.AlreadyOnLevel already => new MappingWriteOutcome.AlreadyOnLevel(already.Type),
                MappingEditOutcome.Changed changed => await Committed(changed.Mapping, [levelId], version, () => true),
                var other => throw new InvalidOperationException($"Adding {named.Name} to {level} of connection {connectionId} answered {other}, which an add never answers."),
            };
        }

        public async Task<CopyPreviewRead> CopyPreview(int targetConnectionId, int sourceConnectionId)
        {
            switch (CopyRefusalOf(targetConnectionId, sourceConnectionId))
            {
                case CopyRefusal.ConnectionNotFound:
                    return new CopyPreviewRead.ConnectionNotFound();
                case CopyRefusal.SameConnection:
                    return new CopyPreviewRead.SameConnection();
                case CopyRefusal.DifferentTrackerKind:
                    return new CopyPreviewRead.DifferentTrackerKind();
                case CopyRefusal.ConnectorUsesNoItemTypes:
                    return new CopyPreviewRead.ConnectorUsesNoItemTypes();
            }

            var structure = await structureStore.Load(CancellationToken.None);
            var levels = LevelsHeldBy(structure);
            var target = await mappingStore.LoadForChange(targetConnectionId, CancellationToken.None);
            var source = await mappingStore.LoadForChange(sourceConnectionId, CancellationToken.None);
            var copy = target.Mapping.CopyFrom(source.Mapping, levels);
            var narrowings = NarrowingsByCopy(copy.Result, levels).Where(each => each.StopsReadingAType).ToList();
            var tracker = connectionRepository.GetById(targetConnectionId)!.WorkTrackingSystem;
            var onBothLevels = structure is null ? copy.Result.TypesOnBothLevels() : copy.Result.TypesOnBothLevelsIn(structure);

            return new CopyPreviewRead.Found(new MappingCopyPreview(
                targetConnectionId,
                sourceConnectionId,
                target.Version,
                source.Version,
                [.. levels.Select(level => new MappedLevel(
                    level.Key,
                    UnitCountOn(level, targetConnectionId),
                    [.. copy.Result.TypesOn(level).Select(type => new MappedType(type, onBothLevels.Contains(type, ItemTypeSpelling.Comparer)))]))],
                [.. copy.Removed.Select(removed => new MappingCopyPreview.RemovedTypeView(removed.Level.Key, removed.Type))],
                [.. narrowings.Select(each => new UnitStoppingReading(each.Id, each.Unit.Name, each.StoppedTypes))],
                [.. narrowings.Where(each => ConnectionMapping.NeedsItemTypes(tracker, each.TypesAfter)).Select(each => new UnitReading(each.Id, each.Unit.Name))],
                copy.IsAlreadyTheSame));
        }

        public async Task<MappingWriteOutcome> Copy(int targetConnectionId, int sourceConnectionId, string targetVersion, string sourceVersion, IReadOnlyList<UnitId> confirmedUnits)
        {
            switch (CopyRefusalOf(targetConnectionId, sourceConnectionId))
            {
                case CopyRefusal.ConnectionNotFound:
                    return new MappingWriteOutcome.ConnectionNotFound();
                case CopyRefusal.SameConnection:
                    return new MappingWriteOutcome.SameConnection();
                case CopyRefusal.DifferentTrackerKind:
                    return new MappingWriteOutcome.DifferentTrackerKind();
                case CopyRefusal.ConnectorUsesNoItemTypes:
                    return new MappingWriteOutcome.ConnectorUsesNoItemTypes();
            }

            var levels = LevelsHeldBy(await structureStore.Load(CancellationToken.None));
            var target = await mappingStore.LoadForChange(targetConnectionId, CancellationToken.None);
            var source = await mappingStore.LoadForChange(sourceConnectionId, CancellationToken.None);
            var copy = target.Mapping.CopyFrom(source.Mapping, levels);
            if (copy.IsAlreadyTheSame)
            {
                return new MappingWriteOutcome.AlreadyTheSame();
            }

            return await CommittedNarrowing(copy.Result, levels, targetVersion, targetConnectionId, confirmedUnits, () => NarrowingsByCopy(copy.Result, levels), new ReadMapping(sourceConnectionId, sourceVersion));
        }

        public async Task<MappingWriteOutcome> Remove(int connectionId, string level, string type, string version, IReadOnlyList<UnitId> confirmedUnits)
        {
            var levelId = new LevelId(level);
            if (await RefusalOf(connectionId, levelId) is { } refused)
            {
                return refused;
            }

            if (ItemTypeName.From(type) is not ItemTypeNameOutcome.Named named)
            {
                return new MappingWriteOutcome.TypeMissing();
            }

            var read = await mappingStore.LoadForChange(connectionId, CancellationToken.None);
            if (read.Mapping.Remove(levelId, named.Name) is not MappingEditOutcome.Changed changed)
            {
                return new MappingWriteOutcome.NotOnLevel(named.Name.Value);
            }

            return await CommittedNarrowing(changed.Mapping, [levelId], version, connectionId, confirmedUnits, () => NarrowingsBy(changed.Mapping, levelId));
        }

        // The narrowed units are found only once the level rows are taken, so the admin's confirmation is checked
        // against the units this write really narrows.
        private async Task<MappingWriteOutcome> CommittedNarrowing(ConnectionMapping changed, IReadOnlyCollection<LevelId> levels, string version, int connectionId, IReadOnlyList<UnitId> confirmedUnits, Func<IReadOnlyList<UnitNarrowing>> narrowingsOfEdit, ReadMapping? alsoRead = null)
        {
            IReadOnlyList<UnitNarrowing> rewritten = [];
            var outcome = await Committed(changed, levels, version, () =>
            {
                var narrowings = narrowingsOfEdit();
                if (!AreTheUnitsConfirmed(narrowings, confirmedUnits))
                {
                    return false;
                }

                rewritten = [.. narrowings.Where(each => each.IsRewritten)];
                Narrow(rewritten, connectionId);
                return true;
            }, alsoRead);

            await PublishNarrowed(outcome, connectionId, rewritten);
            return outcome;
        }

        private async Task PublishNarrowed(MappingWriteOutcome outcome, int connectionId, IReadOnlyList<UnitNarrowing> rewritten)
        {
            if (outcome is MappingWriteOutcome.Done && rewritten.Count > 0)
            {
                await domainEventDispatcher.PublishAsync(new ConnectionFetchShapeChanged(
                    connectionId,
                    [.. rewritten.Where(each => each.Id.IsTeam).Select(each => each.Id.Number)],
                    [.. rewritten.Where(each => each.Id.IsPortfolio).Select(each => each.Id.Number)]));
            }
        }

        // The level rows are taken first, so the units found after them are the ones the edit narrows; the mapping and
        // the narrowed units are then written in the same transaction. A mapping the edit only read is taken for the
        // same levels, so a change to it since the admin looked refuses the write too.
        private async Task<MappingWriteOutcome> Committed(ConnectionMapping changed, IReadOnlyCollection<LevelId> levels, string version, Func<bool> alongside, ReadMapping? alsoRead = null)
        {
            var committed = await mappingStore.InOneTransaction(async cancellationToken =>
            {
                if (!await mappingStore.TakeIfUnchanged(changed.ConnectionId, levels, version, cancellationToken))
                {
                    return false;
                }

                if (alsoRead is not null && !await mappingStore.TakeIfUnchanged(alsoRead.ConnectionId, levels, alsoRead.Version, cancellationToken))
                {
                    return false;
                }

                if (!alongside())
                {
                    return false;
                }

                await mappingStore.Stage(changed, cancellationToken);
                await unitStore.SaveChanges();
                return true;
            }, CancellationToken.None);

            return committed ? new MappingWriteOutcome.Done() : new MappingWriteOutcome.ChangedMeanwhile();
        }

        private CopyRefusal CopyRefusalOf(int targetConnectionId, int sourceConnectionId)
        {
            var target = connectionRepository.GetById(targetConnectionId);
            var source = connectionRepository.GetById(sourceConnectionId);
            if (target is null || source is null)
            {
                return CopyRefusal.ConnectionNotFound;
            }

            if (targetConnectionId == sourceConnectionId)
            {
                return CopyRefusal.SameConnection;
            }

            if (target.WorkTrackingSystem != source.WorkTrackingSystem)
            {
                return CopyRefusal.DifferentTrackerKind;
            }

            return ConnectionMapping.UsesItemTypes(target.WorkTrackingSystem) ? CopyRefusal.None : CopyRefusal.ConnectorUsesNoItemTypes;
        }

        private List<UnitNarrowing> NarrowingsByCopy(ConnectionMapping copied, IReadOnlyList<LevelId> levels)
            => [.. levels.SelectMany(level => NarrowingsBy(copied, level))];

        private static bool AreTheUnitsConfirmed(IReadOnlyList<UnitNarrowing> narrowings, IReadOnlyList<UnitId> confirmedUnits)
            => narrowings.Where(each => each.StopsReadingAType).Select(each => each.Id).ToHashSet().SetEquals(confirmedUnits);

        private void Narrow(IReadOnlyList<UnitNarrowing> rewritten, int connectionId)
        {
            var tracker = connectionRepository.GetById(connectionId)!.WorkTrackingSystem;
            foreach (var narrowing in rewritten)
            {
                WorkTrackingSystemOptionsOwner? tracked = narrowing.Id.IsTeam ? unitReader.FindTeam(narrowing.Id.Number) : unitReader.FindPortfolio(narrowing.Id.Number);
                tracked?.ReadOnly(narrowing.TypesAfter, ConnectionMapping.NeedsItemTypes(tracker, narrowing.TypesAfter));
            }
        }

        private List<UnitNarrowing> NarrowingsBy(ConnectionMapping changed, LevelId level)
        {
            UnitNarrowing NarrowingOf(WorkTrackingSystemOptionsOwner unit, UnitId id) => new(unit, id, changed.NarrowedSubset(level, unit.WorkItemTypes));

            return level == LevelId.Team
                ? [.. unitReader.TeamsStoredOnConnection(changed.ConnectionId).OrderBy(team => team.Id).Select(team => NarrowingOf(team, UnitId.ForTeam(team.Id)))]
                : [.. unitReader.PortfoliosStoredOnConnection(changed.ConnectionId).OrderBy(portfolio => portfolio.Id).Select(portfolio => NarrowingOf(portfolio, UnitId.ForPortfolio(portfolio.Id)))];
        }

        private async Task<MappingWriteOutcome?> RefusalOf(int connectionId, LevelId level)
        {
            var connection = connectionRepository.GetById(connectionId);
            if (connection is null)
            {
                return new MappingWriteOutcome.ConnectionNotFound();
            }

            if (!ConnectionMapping.UsesItemTypes(connection.WorkTrackingSystem))
            {
                return new MappingWriteOutcome.ConnectorUsesNoItemTypes();
            }

            return await Holds(level) ? null : new MappingWriteOutcome.LevelNotFound();
        }

        private async Task<bool> Holds(LevelId level)
            => LevelsHeldBy(await structureStore.Load(CancellationToken.None)).Contains(level);

        // Before the upgrade has built the levels, the two levels of today are the ones a mapping lists.
        private static IReadOnlyList<LevelId> LevelsHeldBy(OrganisationStructure? structure)
            => structure is null ? [LevelId.Team, LevelId.Portfolio] : [.. structure.Levels.OrderBy(level => level.Ordinal).Select(level => level.Id)];

        private int UnitCountOn(LevelId level, int connectionId)
        {
            var counts = level == LevelId.Team ? unitReader.TeamCountsByConnection() : unitReader.PortfolioCountsByConnection();
            return counts.GetValueOrDefault(connectionId);
        }
    }
}
