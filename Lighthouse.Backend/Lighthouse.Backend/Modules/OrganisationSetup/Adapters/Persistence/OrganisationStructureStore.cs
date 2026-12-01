using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class OrganisationStructureStore(LighthouseAppContext context) : IOrganisationStructureStore
    {
        public async Task<OrganisationStructure?> Load(CancellationToken cancellationToken)
        {
            var stored = await StoredRecord(cancellationToken);
            return stored is null ? null : StructureOf(stored);
        }

        public async Task<StructureForChange?> LoadForChange(CancellationToken cancellationToken)
        {
            var stored = await StoredRecord(cancellationToken);
            return stored is null ? null : new StructureForChange(StructureOf(stored), stored.ConcurrencyToken);
        }

        public Task<bool> SaveIfUnchanged(StructureForChange change, CancellationToken cancellationToken) => Task.FromResult(false);

        public async Task Save(OrganisationStructure structure, CancellationToken cancellationToken)
        {
            var stored = await context.OrganisationStructures
                .Include(record => record.Levels)
                .SingleOrDefaultAsync(record => record.Id == OrganisationStructureRecord.TheOnlyKey, cancellationToken);

            if (stored is null)
            {
                stored = new OrganisationStructureRecord();
                context.OrganisationStructures.Add(stored);
            }
            else
            {
                stored.ConcurrencyToken = Guid.NewGuid();
            }

            foreach (var level in structure.Levels)
            {
                var record = stored.Levels.Find(candidate => candidate.Key == level.Id.Key);
                if (record is null)
                {
                    record = new LevelRecord { Key = level.Id.Key };
                    stored.Levels.Add(record);
                }

                record.Ordinal = level.Ordinal;
                record.UnitSingular = level.UnitName.Singular;
                record.UnitPlural = level.UnitName.Plural;
                record.ItemSingular = level.ItemName.Singular;
                record.ItemPlural = level.ItemName.Plural;
                record.FreshnessMinutes = level.Freshness?.MaxAgeMinutes;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private Task<OrganisationStructureRecord?> StoredRecord(CancellationToken cancellationToken)
            => context.OrganisationStructures
                .AsNoTracking()
                .Include(structure => structure.Levels)
                .SingleOrDefaultAsync(structure => structure.Id == OrganisationStructureRecord.TheOnlyKey, cancellationToken);

        private static OrganisationStructure StructureOf(OrganisationStructureRecord stored)
            => new([.. stored.Levels.Select(level => new Level(
                new LevelId(level.Key), level.Ordinal, new TermPair(level.UnitSingular, level.UnitPlural), new TermPair(level.ItemSingular, level.ItemPlural), FreshnessOf(level)))]);

        // A stored value below 1 minute can only come from a hand-edited database; the level is then treated as
        // having none, so the start-up step gives it one again.
        private static DataFreshness? FreshnessOf(LevelRecord level)
            => level.FreshnessMinutes is { } minutes && DataFreshness.Create(minutes) is FreshnessCreation.Created created
                ? created.Freshness
                : null;
    }
}
