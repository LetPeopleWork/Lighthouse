using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class ConnectionMappingStore(LighthouseAppContext context) : IConnectionMappingStore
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

        public async Task<MappingForChange> LoadForChange(int connectionId, CancellationToken cancellationToken)
            => new(await Peek(connectionId, cancellationToken), string.Empty);

        public Task<bool> TakeIfUnchanged(int connectionId, IReadOnlyCollection<LevelId> levels, string version, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task ConfirmUnchanged(int connectionId, LevelId level, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task<bool> InOneTransaction(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken)
            => Task.FromResult(false);

        private async Task<ConnectionMapping> CreateDefaultsOf(int connectionId, CancellationToken cancellationToken)
        {
            var connection = await context.WorkTrackingSystemConnections.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Id == connectionId, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Connection {connectionId} does not exist, so it has no item types to map. Ask for the mapping of a stored connection; "
                    + "the connections are listed under Settings, Connections.");

            return ConnectionMapping.WithCreateDefaults(connection);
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
                var record = stored.Levels.Find(candidate => candidate.LevelKey == level.Key);
                if (record is null)
                {
                    record = new ConnectionLevelMappingRecord { ConnectionId = mapping.ConnectionId, LevelKey = level.Key };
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
