using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class LevelAdministrationService(
        IOrganisationStructureStore structureStore,
        IConnectionMappingStore mappingStore,
        IUpgradeNoteDismissalStore dismissalStore,
        IRepository<TerminologyEntry> terminologyRows,
        IDomainEventDispatcher domainEvents) : ILevelAdministration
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

        public Task<LevelWriteOutcome> RemoveLevelAbove() => Task.FromResult<LevelWriteOutcome>(new LevelWriteOutcome.NotFound());

        public Task<LevelWriteOutcome> AddLevelAbove() => Task.FromResult<LevelWriteOutcome>(new LevelWriteOutcome.NotFound());

        // The rows are only changed here; the compare-and-set save commits them with the level in one transaction,
        // so a lost save leaves them as they were.
        private async Task<LevelWriteOutcome> SaveTheRename(StructureForChange read, LevelId level)
        {
            var words = TerminologyWords.Of(read.Structure);
            foreach (var key in TerminologyWords.KeysOf(level))
            {
                var row = terminologyRows.GetByPredicate(entry => entry.Key == key);
                if (row is not null)
                {
                    row.Value = row.ValueRendering(words.WordFor(key));
                }
            }

            if (!await structureStore.SaveIfUnchanged(read, CancellationToken.None))
            {
                return new LevelWriteOutcome.ChangedMeanwhile();
            }

            await domainEvents.PublishAsync(new LevelRenamed(level.Key));
            return new LevelWriteOutcome.Done();
        }
    }
}
