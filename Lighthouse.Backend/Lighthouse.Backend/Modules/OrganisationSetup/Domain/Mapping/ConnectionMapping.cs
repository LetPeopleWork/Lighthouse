using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>
    /// The item types one connection lists per level, once per level whatever the case, in the mapping's own
    /// spelling. A type may sit on both levels of one connection; nothing blocks it.
    /// </summary>
    public sealed class ConnectionMapping
    {
        private readonly Dictionary<LevelId, IReadOnlyList<string>> typesByLevel;
        private readonly Dictionary<LevelId, MappingOrigin> originByLevel;

        private ConnectionMapping(int connectionId, IReadOnlyDictionary<LevelId, IReadOnlyList<string>> typesByLevel, IReadOnlyDictionary<LevelId, MappingOrigin> originByLevel)
        {
            ConnectionId = connectionId;
            this.typesByLevel = typesByLevel.ToDictionary(level => level.Key, level => OnceEachWhateverTheCase(level.Value));
            this.originByLevel = originByLevel.ToDictionary(level => level.Key, level => level.Value);
        }

        public int ConnectionId { get; }

        /// <summary>The levels this connection has a list for; a level without one is absent.</summary>
        public IReadOnlyCollection<LevelId> MappedLevels => typesByLevel.Keys;

        /// <summary>
        /// Today's create defaults: the types a new Team or Portfolio starts with, or nothing on a connector that has
        /// no item types. Both levels are on their create defaults, so a unit may still add the types it reads.
        /// </summary>
        public static ConnectionMapping WithCreateDefaults(int connectionId, bool connectorUsesItemTypes)
            => new(connectionId,
                new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = connectorUsesItemTypes ? new Team().WorkItemTypes : [],
                    [LevelId.Portfolio] = connectorUsesItemTypes ? new Portfolio().WorkItemTypes : [],
                },
                new Dictionary<LevelId, MappingOrigin>
                {
                    [LevelId.Team] = MappingOrigin.CreateDefaults,
                    [LevelId.Portfolio] = MappingOrigin.CreateDefaults,
                });

        public static ConnectionMapping WithCreateDefaults(WorkTrackingSystemConnection connection)
            => WithCreateDefaults(connection.Id, UsesItemTypes(connection.WorkTrackingSystem));

        /// <summary>A mapping whose every level was filled from the units found on the connection.</summary>
        public static ConnectionMapping From(int connectionId, IReadOnlyDictionary<LevelId, IReadOnlyList<string>> typesByLevel)
            => new(connectionId, typesByLevel, typesByLevel.Keys.ToDictionary(level => level, _ => MappingOrigin.FilledFromUnits));

        public static ConnectionMapping From(int connectionId, IReadOnlyDictionary<LevelId, IReadOnlyList<string>> typesByLevel, IReadOnlyDictionary<LevelId, MappingOrigin> originByLevel)
            => new(connectionId, typesByLevel, originByLevel);

        // A level nobody recorded the origin of is held to its list in full, as an upgrade-filled one is.
        public MappingOrigin OriginOf(LevelId level)
            => originByLevel.TryGetValue(level, out var origin) ? origin : MappingOrigin.FilledFromUnits;

        // Linear has no item types: a unit there reads every item its query returns.
        public static bool UsesItemTypes(WorkTrackingSystems tracker) => tracker != WorkTrackingSystems.Linear;

        // A Jira, Azure DevOps or CSV query is narrowed by its item types, so a unit there with none would fetch
        // nothing and lose its data; ServiceNow and Linear read what their query returns.
        public static bool NeedsItemTypes(WorkTrackingSystems tracker, IReadOnlyCollection<string> types)
            => types.Count == 0 && tracker is WorkTrackingSystems.Jira or WorkTrackingSystems.AzureDevOps or WorkTrackingSystems.Csv;

        /// <summary>
        /// The share of the level's list a unit asking for these types reads. Nobody chose the create defaults for
        /// this connection, so a level still on them takes a type it does not list, after the listed ones and in the
        /// spelling asked for, and stays on its defaults; any other level refuses such a type and names it.
        /// </summary>
        public ResolveOutcome Resolve(LevelId level, IEnumerable<string> requested)
        {
            var wanted = requested.ToList();
            var notListed = wanted.Where(type => !Lists(level, type)).ToList();

            if (notListed.Count > 0 && OriginOf(level) != MappingOrigin.CreateDefaults)
            {
                return new ResolveOutcome.TypeNotMapped(notListed[0], level, ConnectionId);
            }

            var mapping = notListed.Count == 0 ? this : WidenedBy(level, notListed);
            return new ResolveOutcome.MappedSubset([.. mapping.TypesOn(level).Where(type => wanted.Contains(type, StringComparer.OrdinalIgnoreCase))], mapping);
        }

        public bool Lists(LevelId level, string type) => TypesOn(level).Contains(type, StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<string> TypesOn(LevelId level)
            => typesByLevel.TryGetValue(level, out var types) ? types : [];

        public IReadOnlyList<string> TypesOnBothLevels()
        {
            var portfolio = TypesOn(LevelId.Portfolio);
            return [.. TypesOn(LevelId.Team).Where(type => portfolio.Contains(type, StringComparer.OrdinalIgnoreCase))];
        }

        /// <summary>
        /// The types on both levels an admin is told about after the upgrade: none once the structure has no level
        /// above the Team level, since then nothing can read a type twice.
        /// </summary>
        public IReadOnlyList<string> TypesOnBothLevelsIn(OrganisationStructure structure)
            => structure.Levels.Any(level => level.Id == LevelId.Portfolio) ? TypesOnBothLevels() : [];

        private ConnectionMapping WidenedBy(LevelId level, IEnumerable<string> added)
        {
            var widened = typesByLevel.ToDictionary(each => each.Key, each => each.Value);
            widened[level] = [.. TypesOn(level), .. added];
            return new ConnectionMapping(ConnectionId, widened, originByLevel);
        }

        private static IReadOnlyList<string> OnceEachWhateverTheCase(IEnumerable<string> types)
            => [.. types.Distinct(StringComparer.OrdinalIgnoreCase)];
    }
}
