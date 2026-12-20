using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class ConnectionMappingStore(LighthouseAppContext context, IOrganisationStructureStore structureStore) : IConnectionMappingStore
    {
        public async Task<ConnectionMapping> ForConnection(int connectionId, CancellationToken cancellationToken)
        {
            var stored = await Tracked(connectionId, cancellationToken);
            if (stored is not null)
            {
                return ToMapping(stored);
            }

            var defaults = await CreateDefaultsOf(connectionId, cancellationToken);
            Stage(defaults, null);
            return defaults;
        }

        public async Task<ConnectionMapping> Peek(int connectionId, CancellationToken cancellationToken)
        {
            var stored = context.ConnectionMappings.Local.FirstOrDefault(mapping => mapping.ConnectionId == connectionId)
                ?? await context.ConnectionMappings.AsNoTracking()
                    .Include(mapping => mapping.Levels)
                    .SingleOrDefaultAsync(mapping => mapping.ConnectionId == connectionId, cancellationToken);

            return stored is null ? await CreateDefaultsOf(connectionId, cancellationToken) : ToMapping(stored);
        }

        public async Task Stage(ConnectionMapping mapping, CancellationToken cancellationToken)
            => Stage(mapping, await Tracked(mapping.ConnectionId, cancellationToken));

        public async Task<IReadOnlyList<ConnectionMapping>> All(CancellationToken cancellationToken)
        {
            var stored = await context.ConnectionMappings.AsNoTracking()
                .Include(mapping => mapping.Levels)
                .OrderBy(mapping => mapping.ConnectionId)
                .ToListAsync(cancellationToken);

            return [.. stored.Select(ToMapping)];
        }

        public async Task Save(ConnectionMapping mapping, CancellationToken cancellationToken)
        {
            var stored = await Tracked(mapping.ConnectionId, cancellationToken);

            Stage(mapping, stored);
            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteRowsOn(int connectionId, IReadOnlyCollection<LevelId> levels, CancellationToken cancellationToken)
        {
            List<int> levelKeys = [.. levels.Select(level => level.Id)];
            await context.ConnectionLevelMappings
                .Where(row => row.ConnectionId == connectionId && levelKeys.Contains(row.LevelKey))
                .ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<MappingForChange> LoadForChange(int connectionId, CancellationToken cancellationToken)
        {
            var stored = await context.ConnectionMappings.AsNoTracking()
                .Include(mapping => mapping.Levels)
                .SingleOrDefaultAsync(mapping => mapping.ConnectionId == connectionId, cancellationToken);

            return stored is null
                ? new MappingForChange(await CreateDefaultsOf(connectionId, cancellationToken), MappingVersion.NothingStored)
                : new MappingForChange(ToMapping(stored), MappingVersion.Of(stored.Levels));
        }

        /// <remarks>
        /// Each row is claimed by one conditional update on the token it was read with, so of two writes that read the
        /// same row exactly one takes it. A level that had no row when it was read must still have none.
        /// </remarks>
        public async Task<bool> TakeIfUnchanged(int connectionId, IReadOnlyCollection<LevelId> levels, string version, CancellationToken cancellationToken)
        {
            if (MappingVersion.Parse(version) is not { } tokens)
            {
                return false;
            }

            foreach (var level in levels)
            {
                if (!await TakeIfUnchanged(connectionId, level, tokens.GetValueOrDefault(MappingVersion.KeyOf(level.Id)), cancellationToken))
                {
                    return false;
                }
            }

            return true;
        }

        public Task ConfirmUnchanged(int connectionId, LevelId level, CancellationToken cancellationToken)
        {
            var read = context.ChangeTracker.Entries<ConnectionLevelMappingRecord>()
                .FirstOrDefault(entry => entry.Entity.ConnectionId == connectionId && entry.Entity.LevelKey == level.Id && entry.State == EntityState.Unchanged);

            // Written back with the token it was read with: the save then fails as a conflict once an admin edit has
            // changed the row, and two unit saves that confirm the same row do not refuse each other.
            if (read is not null)
            {
                read.Property(record => record.ConcurrencyToken).IsModified = true;
            }

            return Task.CompletedTask;
        }

        public async Task<bool> InOneTransaction(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken)
        {
            var strategy = context.Database.CreateExecutionStrategy();
            try
            {
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
                    if (!await work(cancellationToken))
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return false;
                    }

                    await transaction.CommitAsync(cancellationToken);
                    return true;
                });
            }
            catch (DbUpdateConcurrencyException conflict) when (conflict.Entries.All(entry => entry.Entity is ConnectionLevelMappingRecord or ConnectionMappingRecord))
            {
                // Another write changed a mapping row this work read or confirmed; nothing of the work was kept.
                return false;
            }
        }

        private async Task<bool> TakeIfUnchanged(int connectionId, LevelId level, Guid? readToken, CancellationToken cancellationToken)
        {
            var rows = context.ConnectionLevelMappings.Where(row => row.ConnectionId == connectionId && row.LevelKey == level.Id);
            if (readToken is not { } token)
            {
                return !await rows.AnyAsync(cancellationToken);
            }

            var nextToken = Guid.NewGuid();
            var taken = await rows.Where(row => row.ConcurrencyToken == token)
                .ExecuteUpdateAsync(row => row.SetProperty(stored => stored.ConcurrencyToken, nextToken), cancellationToken);
            return taken == 1;
        }

        private async Task<ConnectionMapping> CreateDefaultsOf(int connectionId, CancellationToken cancellationToken)
        {
            var connection = await context.WorkTrackingSystemConnections.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Id == connectionId, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Connection {connectionId} does not exist, so it has no item types to map. Ask for the mapping of a stored connection; "
                    + "the connections are listed under Settings, Connections.");

            return LevelsInReach.Of(await structureStore.Load(cancellationToken), connection.WorkTrackingSystem).CreateDefaultsOf(connection);
        }

        // A row staged earlier in this unit of work, such as the create defaults a first need added, is not in the
        // database yet; it is the one to read and change, or a second row for the same connection would be added.
        private async Task<ConnectionMappingRecord?> Tracked(int connectionId, CancellationToken cancellationToken)
            => context.ConnectionMappings.Local.FirstOrDefault(mapping => mapping.ConnectionId == connectionId)
                ?? await context.ConnectionMappings
                    .Include(mapping => mapping.Levels)
                    .SingleOrDefaultAsync(mapping => mapping.ConnectionId == connectionId, cancellationToken);

        private void Stage(ConnectionMapping mapping, ConnectionMappingRecord? stored)
        {
            if (stored is null)
            {
                stored = new ConnectionMappingRecord { ConnectionId = mapping.ConnectionId };
                context.ConnectionMappings.Add(stored);
            }

            stored.Levels.RemoveAll(level => !mapping.MappedLevels.Contains(new LevelId(level.LevelKey)));

            foreach (var level in mapping.MappedLevels)
            {
                var record = stored.Levels.Find(candidate => candidate.LevelKey == level.Id);
                if (record is null)
                {
                    record = new ConnectionLevelMappingRecord { ConnectionId = mapping.ConnectionId, LevelKey = level.Id };
                    stored.Levels.Add(record);
                }

                var origin = mapping.OriginOf(level).ToString();
                if (record.ItemTypes.SequenceEqual(mapping.TypesOn(level), StringComparer.Ordinal) && record.Origin == origin)
                {
                    continue;
                }

                record.ItemTypes = [.. mapping.TypesOn(level)];
                record.Origin = origin;
                record.ConcurrencyToken = Guid.NewGuid();
            }
        }

        private static ConnectionMapping ToMapping(ConnectionMappingRecord stored)
            => ConnectionMapping.From(
                stored.ConnectionId,
                stored.Levels.ToDictionary(level => new LevelId(level.LevelKey), level => (IReadOnlyList<string>)level.ItemTypes),
                stored.Levels.ToDictionary(level => new LevelId(level.LevelKey), level => OriginOf(level)));

        // A row whose origin cannot be read is held to its list in full, which refuses rather than widens.
        private static MappingOrigin OriginOf(ConnectionLevelMappingRecord level)
            => Enum.TryParse<MappingOrigin>(level.Origin, out var origin) && Enum.IsDefined(origin) ? origin : MappingOrigin.FilledFromUnits;
    }
}
