using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>
    /// A System Admin's edits of one connection's mapping. Every write is decided on the version the admin read: it
    /// first takes the level row it changes while that row still carries the version, and a removal then narrows
    /// exactly the units the admin was shown, all in one transaction.
    /// </summary>
    public sealed class ConnectionMappingAdministrationService(
        IConnectionMappingStore mappingStore,
        IConnectionReader connections,
        IOrganisationStructureStore structureStore,
        IUnitReader unitReader,
        IUnitStore unitStore,
        IDomainEventDispatcher domainEventDispatcher) : IConnectionMappingAdministration
    {
        public async Task<MappingRead> Read(int connectionId)
        {
            var connection = connections.Find(connectionId);
            if (connection is null)
            {
                return new MappingRead.ConnectionNotFound();
            }

            var read = await mappingStore.LoadForChange(connectionId, CancellationToken.None);
            var structure = await structureStore.Load(CancellationToken.None);
            var levels = MappedLevelsOf(read.Mapping, structure, LevelsInReach.Of(structure, connection.WorkTrackingSystem));

            return new MappingRead.Found(new ConnectionMappingDetail(connectionId, ConnectionMapping.UsesItemTypes(connection.WorkTrackingSystem), read.Version, levels));
        }

        public async Task<ReadersRead> ReadersOf(int connectionId, LevelId level, string type)
        {
            var connection = connections.Find(connectionId);
            if (connection is null)
            {
                return new ReadersRead.ConnectionNotFound();
            }

            var levelId = level;
            if (!LevelsInReach.Of(await structureStore.Load(CancellationToken.None), connection.WorkTrackingSystem).Holds(levelId))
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

            return new ReadersRead.Found([.. NarrowingsOn(changed.Mapping, [levelId]).Where(each => each.StopsReadingAType).Select(each => new UnitReading(each.Id, each.Unit.Name))]);
        }

        public async Task<MappingWriteOutcome> Add(int connectionId, LevelId level, string type, string version)
        {
            var levelId = level;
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

        public async Task<IReadOnlyList<ProposedLevel>> Proposals(WorkTrackingSystems tracker)
            => LevelsInReach.Of(await structureStore.Load(CancellationToken.None), tracker).Proposal(tracker);

        public async Task<MappingWriteOutcome> SetStartingTypes(int connectionId, IReadOnlyList<LevelTypes> levels)
        {
            if (ConnectionRefusalOf(connectionId) is { } notUsable)
            {
                return notUsable;
            }

            foreach (var each in levels)
            {
                if (await RefusalOf(connectionId, each.Level) is { } refused)
                {
                    return refused;
                }
            }

            var chosen = new List<(LevelId Level, IReadOnlyList<ItemTypeName> Types)>();
            foreach (var each in levels)
            {
                var names = each.Types.Select(ItemTypeName.From).OfType<ItemTypeNameOutcome.Named>().Select(named => named.Name).ToList();
                if (names.Count != each.Types.Count)
                {
                    return new MappingWriteOutcome.TypeMissing();
                }

                chosen.Add((each.Level, names));
            }

            var read = await mappingStore.LoadForChange(connectionId, CancellationToken.None);
            if (read.Mapping.StartWith(chosen) is not MappingEditOutcome.Changed changed)
            {
                return new MappingWriteOutcome.ChangedMeanwhile();
            }

            var reach = LevelsInReach.Of(await structureStore.Load(CancellationToken.None), connections.Find(connectionId)!.WorkTrackingSystem);
            return await Committed(changed.Mapping, reach.Levels(), read.Version, () => true);
        }

        public async Task<CopyPreviewRead> CopyPreview(int targetConnectionId, int sourceConnectionId)
        {
            switch (CopyRefusalOf(targetConnectionId, sourceConnectionId))
            {
                case CopyRefusal.TargetNotFound:
                    return new CopyPreviewRead.ConnectionNotFound(targetConnectionId);
                case CopyRefusal.SourceNotFound:
                    return new CopyPreviewRead.ConnectionNotFound(sourceConnectionId);
                case CopyRefusal.SameConnection:
                    return new CopyPreviewRead.SameConnection();
                case CopyRefusal.DifferentTrackerKind:
                    return new CopyPreviewRead.DifferentTrackerKind();
                case CopyRefusal.ConnectorUsesNoItemTypes:
                    return new CopyPreviewRead.ConnectorUsesNoItemTypes();
            }

            var structure = await structureStore.Load(CancellationToken.None);
            var tracker = connections.Find(targetConnectionId)!.WorkTrackingSystem;
            var reach = LevelsInReach.Of(structure, tracker);
            var levels = reach.Levels();
            var target = await mappingStore.LoadForChange(targetConnectionId, CancellationToken.None);
            var source = await mappingStore.LoadForChange(sourceConnectionId, CancellationToken.None);
            var copy = target.Mapping.CopyFrom(source.Mapping, levels);
            var narrowings = NarrowingsOn(copy.Result, levels).Where(each => each.StopsReadingAType).ToList();

            return new CopyPreviewRead.Found(new MappingCopyPreview(
                targetConnectionId,
                sourceConnectionId,
                target.Version,
                source.Version,
                MappedLevelsOf(copy.Result, structure, reach),
                [.. copy.Removed.Select(removed => new MappingCopyPreview.RemovedTypeView(removed.Level, removed.Type))],
                [.. narrowings.Select(each => new UnitStoppingReading(each.Id, each.Unit.Name, each.StoppedTypes))],
                [.. narrowings.Where(each => ConnectionMapping.NeedsItemTypes(tracker, each.TypesAfter)).Select(each => new UnitReading(each.Id, each.Unit.Name))],
                copy.IsAlreadyTheSame));
        }

        public async Task<MappingWriteOutcome> Copy(int targetConnectionId, int sourceConnectionId, string targetVersion, string sourceVersion, IReadOnlyList<UnitId> confirmedUnits)
        {
            switch (CopyRefusalOf(targetConnectionId, sourceConnectionId))
            {
                case CopyRefusal.TargetNotFound:
                    return new MappingWriteOutcome.ConnectionNotFound(targetConnectionId);
                case CopyRefusal.SourceNotFound:
                    return new MappingWriteOutcome.ConnectionNotFound(sourceConnectionId);
                case CopyRefusal.SameConnection:
                    return new MappingWriteOutcome.SameConnection();
                case CopyRefusal.DifferentTrackerKind:
                    return new MappingWriteOutcome.DifferentTrackerKind();
                case CopyRefusal.ConnectorUsesNoItemTypes:
                    return new MappingWriteOutcome.ConnectorUsesNoItemTypes();
            }

            var levels = LevelsInReach.Of(await structureStore.Load(CancellationToken.None), connections.Find(targetConnectionId)!.WorkTrackingSystem).Levels();
            var target = await mappingStore.LoadForChange(targetConnectionId, CancellationToken.None);
            var source = await mappingStore.LoadForChange(sourceConnectionId, CancellationToken.None);
            var copy = target.Mapping.CopyFrom(source.Mapping, levels);
            if (copy.IsAlreadyTheSame)
            {
                return new MappingWriteOutcome.AlreadyTheSame();
            }

            return await CommittedNarrowing(copy.Result, levels, targetVersion, targetConnectionId, confirmedUnits, new ReadMapping(sourceConnectionId, sourceVersion));
        }

        public async Task<MappingWriteOutcome> Remove(int connectionId, LevelId level, string type, string version, IReadOnlyList<UnitId> confirmedUnits)
        {
            var levelId = level;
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

            return await CommittedNarrowing(changed.Mapping, [levelId], version, connectionId, confirmedUnits);
        }

        // The narrowed units are found only once the level rows are taken, so the admin's confirmation is checked
        // against the units this write really narrows.
        private async Task<MappingWriteOutcome> CommittedNarrowing(ConnectionMapping changed, IReadOnlyCollection<LevelId> levels, string version, int connectionId, IReadOnlyList<UnitId> confirmedUnits, ReadMapping? alsoRead = null)
        {
            IReadOnlyList<UnitNarrowing> rewritten = [];
            var outcome = await Committed(changed, levels, version, () =>
            {
                var narrowings = NarrowingsOn(changed, levels);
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
                    [.. rewritten.Where(each => each.Id.IsUpper).Select(each => each.Id.Number)]));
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
            var target = connections.Find(targetConnectionId);
            var source = connections.Find(sourceConnectionId);
            if (target is null)
            {
                return CopyRefusal.TargetNotFound;
            }

            if (source is null)
            {
                return CopyRefusal.SourceNotFound;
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

        private static bool AreTheUnitsConfirmed(IReadOnlyList<UnitNarrowing> narrowings, IReadOnlyList<UnitId> confirmedUnits)
            => narrowings.Where(each => each.StopsReadingAType).Select(each => each.Id).ToHashSet().SetEquals(confirmedUnits);

        private void Narrow(IReadOnlyList<UnitNarrowing> rewritten, int connectionId)
        {
            var tracker = connections.Find(connectionId)!.WorkTrackingSystem;
            foreach (var narrowing in rewritten)
            {
                Unit? tracked = narrowing.Id.IsTeam ? unitReader.FindTeam(narrowing.Id.Number) : unitReader.FindUpperUnit(narrowing.Id.Number);
                tracked?.ReadOnly(narrowing.TypesAfter, ConnectionMapping.NeedsItemTypes(tracker, narrowing.TypesAfter));
            }
        }

        private List<UnitNarrowing> NarrowingsOn(ConnectionMapping changed, IReadOnlyCollection<LevelId> levels)
            => [.. levels.SelectMany(level => NarrowingsOn(changed, level))];

        private List<UnitNarrowing> NarrowingsOn(ConnectionMapping changed, LevelId level)
        {
            UnitNarrowing NarrowingOf(Unit unit, UnitId id) => new(unit, id, changed.NarrowedSubset(level, unit.WorkItemTypes));

            return level == LevelId.Team
                ? [.. unitReader.TeamsStoredOnConnection(changed.ConnectionId).OrderBy(team => team.Id).Select(team => NarrowingOf(team, UnitId.ForTeam(team.Id)))]
                : [.. unitReader.PortfoliosStoredOnConnection(changed.ConnectionId).Where(portfolio => LevelId.Of(portfolio) == level).OrderBy(portfolio => portfolio.Id).Select(portfolio => NarrowingOf(portfolio, UnitId.Of(portfolio)))];
        }

        private MappingWriteOutcome? ConnectionRefusalOf(int connectionId)
        {
            var connection = connections.Find(connectionId);
            if (connection is null)
            {
                return new MappingWriteOutcome.ConnectionNotFound(connectionId);
            }

            return ConnectionMapping.UsesItemTypes(connection.WorkTrackingSystem) ? null : new MappingWriteOutcome.ConnectorUsesNoItemTypes();
        }

        private async Task<MappingWriteOutcome?> RefusalOf(int connectionId, LevelId level)
        {
            if (ConnectionRefusalOf(connectionId) is { } notUsable)
            {
                return notUsable;
            }

            var connection = connections.Find(connectionId)!;
            var reach = LevelsInReach.Of(await structureStore.Load(CancellationToken.None), connection.WorkTrackingSystem);
            if (!reach.Holds(level))
            {
                return new MappingWriteOutcome.LevelNotFound(level);
            }

            return reach.Fills(level) ? null : new MappingWriteOutcome.LevelNotFilledByConnector(connection.WorkTrackingSystem, reach.HighestLevel);
        }

        private List<MappedLevel> MappedLevelsOf(ConnectionMapping mapping, OrganisationStructure? structure, LevelsInReach reach)
        {
            var onBothLevels = structure is null ? mapping.TypesOnBothLevels() : mapping.TypesOnBothLevelsIn(structure);
            return [.. reach.Levels().Select(level => new MappedLevel(
                level,
                unitReader.UnitCountOn(level, mapping.ConnectionId),
                [.. mapping.TypesOn(level).Select(type => new MappedType(type, onBothLevels.Contains(type, ItemTypeSpelling.Comparer)))])
            {
                WriteBackScope = reach.WriteBackScopeOf(level),
            })];
        }
    }
}
