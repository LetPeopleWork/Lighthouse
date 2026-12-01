using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class LevelAdministrationService(
        IOrganisationStructureStore structureStore,
        IConnectionMappingStore mappingStore,
        IUpgradeNoteDismissalStore dismissalStore,
        IDomainEventDispatcher domainEvents,
        ILevelUnitCount unitCount,
        LevelTerminologyRows terminologyRows,
        LevelAddBack levelAddBack) : ILevelAdministration
    {
        public async Task<LevelWriteOutcome> Rename(string level, LevelNames names)
        {
            var read = await structureStore.LoadForChange(CancellationToken.None);
            if (read is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            var renamed = new LevelId(level);
            return read.Structure.Rename(renamed, names.UnitName, names.ItemName) switch
            {
                RenameOutcome.Renamed => await SaveTheRename(read, renamed),
                RenameOutcome.NameMissing missing => new LevelWriteOutcome.NameMissing(missing.Fields),
                _ => new LevelWriteOutcome.NotFound(),
            };
        }

        public async Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type)
        {
            var structure = await structureStore.Load(CancellationToken.None);
            if (structure is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            var mappings = await mappingStore.All(CancellationToken.None);
            var shown = mappings
                .Where(mapping => mapping.ConnectionId == connectionId)
                .SelectMany(mapping => mapping.TypesOnBothLevelsIn(structure))
                .FirstOrDefault(candidate => ItemTypeSpelling.AreSame(candidate, type));
            if (shown is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            // A pair dismissed already is the same line dismissed again, so the dismissal is done either way.
            await dismissalStore.Dismiss(connectionId, shown, CancellationToken.None);
            return new LevelWriteOutcome.Done();
        }

        // A lost compare-and-set is not tried again: the admin decided on the structure they saw and must see the
        // new one first.
        public async Task<LevelWriteOutcome> RemoveLevelAbove()
        {
            var read = await structureStore.LoadForChange(CancellationToken.None);
            if (read is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            var unitsOnIt = await unitCount.UnitsOn(LevelId.Portfolio, CancellationToken.None);
            return read.Structure.RemoveLevelAbove(unitsOnIt) switch
            {
                LevelRemovalOutcome.Removed removed => await SaveTheRemoval(read, removed.Level),
                LevelRemovalOutcome.StillHoldsUnits holding => new LevelWriteOutcome.StillHoldsUnits(holding.Count, holding.UnitName.Plural),
                _ => new LevelWriteOutcome.NotFound(),
            };
        }

        public Task<LevelWriteOutcome> AddLevelAbove() => levelAddBack.AddLevelAbove();

        // The rows are only changed here; the compare-and-set save commits them with the level in one transaction,
        // so a lost save leaves them as they were.
        private async Task<LevelWriteOutcome> SaveTheRename(StructureForChange read, LevelId level)
        {
            terminologyRows.Follow(read.Structure, level);
            if (!await structureStore.SaveIfUnchanged(read, CancellationToken.None))
            {
                return new LevelWriteOutcome.ChangedMeanwhile();
            }

            await domainEvents.PublishAsync(new LevelRenamed(level.Key));
            return new LevelWriteOutcome.Done();
        }

        // The rows of a removed level stay as they are, so a previous release rolled back to still finds words in them.
        private async Task<LevelWriteOutcome> SaveTheRemoval(StructureForChange read, LevelId level)
        {
            if (!await structureStore.SaveIfUnchanged(read, CancellationToken.None))
            {
                return new LevelWriteOutcome.ChangedMeanwhile();
            }

            await domainEvents.PublishAsync(new LevelRemoved(level.Key));
            return new LevelWriteOutcome.Done();
        }
    }
}
