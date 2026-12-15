using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Models;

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
        public async Task<LevelWriteOutcome> Rename(LevelId level, LevelNames names)
        {
            var read = await structureStore.LoadForChange(CancellationToken.None);
            if (read is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            var renamed = level;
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

            var unitsOnIt = await unitCount.UnitsOn(read.Structure.Top, CancellationToken.None);
            return read.Structure.RemoveLevelAbove(unitsOnIt) switch
            {
                LevelRemovalOutcome.Removed removed => await SaveTheRemoval(read, removed.Level),
                LevelRemovalOutcome.StillHoldsUnits holding => new LevelWriteOutcome.StillHoldsUnits(holding.Count, holding.UnitName.Plural),
                _ => new LevelWriteOutcome.NotFound(),
            };
        }

        public Task<LevelWriteOutcome> AddLevelAbove() => levelAddBack.AddLevelAbove();

        public async Task<LevelWriteOutcome> AddLevelAbove(LevelId below, LevelNames names)
        {
            ArgumentNullException.ThrowIfNull(names);
            var read = await structureStore.LoadForChange(CancellationToken.None);
            if (read is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            return read.Structure.AddLevelAbove(below, names.UnitName, names.ItemName, levelAddBack.AllowanceForANewLevel(), DataFreshness.NewInstallDefault) switch
            {
                LevelAddOutcome.Added added => await SaveTheAdd(read, added.Level),
                LevelAddOutcome.NameMissing missing => new LevelWriteOutcome.NameMissing(missing.Fields),
                LevelAddOutcome.NeedsPremium => new LevelWriteOutcome.NeedsPremium(),
                _ => new LevelWriteOutcome.NotFound(),
            };
        }

        public async Task<LevelWriteOutcome> AddLevelOnTop(LevelNames names)
        {
            ArgumentNullException.ThrowIfNull(names);
            var read = await structureStore.LoadForChange(CancellationToken.None);
            return read is null
                ? new LevelWriteOutcome.NotFound()
                : await AddLevelAbove(read.Structure.Top, names);
        }

        private Task<LevelWriteOutcome> SaveTheAdd(StructureForChange read, LevelId level)
        {
            terminologyRows.Follow(read.Structure, level);
            var rightAboveTheLeaf = read.Structure.RightAboveTheLeaf
                ?? throw new InvalidOperationException($"Level {level} was added, but the structure holds no level right above the leaf level.");
            return SavedAndAnnounced(read, new LevelIntroduced(level, rightAboveTheLeaf));
        }

        // The rows are only changed here; the compare-and-set save commits them with the level in one transaction,
        // so a lost save leaves them as they were.
        private Task<LevelWriteOutcome> SaveTheRename(StructureForChange read, LevelId level)
        {
            terminologyRows.Follow(read.Structure, level);
            return SavedAndAnnounced(read, new LevelRenamed(level));
        }

        // The rows of a removed level stay as they are, so a previous release rolled back to still finds words in them.
        private Task<LevelWriteOutcome> SaveTheRemoval(StructureForChange read, LevelId level)
            => SavedAndAnnounced(read, new LevelRemoved(level));

        // The announcement goes out only once the compare-and-set has saved, so a lost save announces nothing.
        private async Task<LevelWriteOutcome> SavedAndAnnounced<TEvent>(StructureForChange read, TEvent announcement)
            where TEvent : IDomainEvent
        {
            if (!await structureStore.SaveIfUnchanged(read, CancellationToken.None))
            {
                return new LevelWriteOutcome.ChangedMeanwhile();
            }

            await domainEvents.PublishAsync(announcement);
            return new LevelWriteOutcome.Done();
        }
    }
}
