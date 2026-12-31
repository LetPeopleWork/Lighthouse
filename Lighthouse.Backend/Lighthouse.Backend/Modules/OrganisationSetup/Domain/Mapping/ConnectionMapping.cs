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

        /// <summary>The same mapping with the rows of these levels only.</summary>
        public ConnectionMapping OnlyOn(IReadOnlyCollection<LevelId> levels)
            => new(ConnectionId,
                typesByLevel.Where(level => levels.Contains(level.Key)).ToDictionary(level => level.Key, level => level.Value),
                originByLevel.Where(level => levels.Contains(level.Key)).ToDictionary(level => level.Key, level => level.Value));

        /// <summary>A mapping whose every level was filled from the units found on the connection.</summary>
        public static ConnectionMapping From(int connectionId, IReadOnlyDictionary<LevelId, IReadOnlyList<string>> typesByLevel)
            => new(connectionId, typesByLevel, typesByLevel.Keys.ToDictionary(level => level, _ => MappingOrigin.FilledFromUnits));

        public static ConnectionMapping From(int connectionId, IReadOnlyDictionary<LevelId, IReadOnlyList<string>> typesByLevel, IReadOnlyDictionary<LevelId, MappingOrigin> originByLevel)
            => new(connectionId, typesByLevel, originByLevel);

        // A level nobody recorded the origin of is held to its list in full, as an upgrade-filled one is.
        public MappingOrigin OriginOf(LevelId level)
            => originByLevel.TryGetValue(level, out var origin) ? origin : MappingOrigin.FilledFromUnits;

        // Linear has no item types, so a unit there reads every item its query returns. A card may have a type, but the
        // workflow file alone says which cards belong together.
        public static bool UsesItemTypes(WorkTrackingSystems tracker) => tracker is not (WorkTrackingSystems.Linear or WorkTrackingSystems.KanbanAsCode);

        // A Jira, Azure DevOps or CSV query is narrowed by its item types, so a unit there with none would fetch
        // nothing and lose its data; the other trackers read
        // what their query returns.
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
            return new ResolveOutcome.MappedSubset([.. mapping.TypesOn(level).Where(type => wanted.Contains(type, ItemTypeSpelling.Comparer))], mapping);
        }

        /// <summary>
        /// Whether a unit on the level can find items through this connection: a tracker without item types reads
        /// whatever its query returns, any other needs at least one type listed.
        /// </summary>
        public bool IsMappedOn(LevelId level, WorkTrackingSystems tracker)
            => !UsesItemTypes(tracker) || TypesOn(level).Count > 0;

        public bool Lists(LevelId level, string type) => TypesOn(level).Contains(type, ItemTypeSpelling.Comparer);

        public IReadOnlyList<string> TypesOn(LevelId level)
            => typesByLevel.TryGetValue(level, out var types) ? types : [];

        public IReadOnlyList<string> TypesOnBothLevels()
        {
            var portfolio = TypesOn(LevelId.Portfolio);
            return [.. TypesOn(LevelId.Team).Where(type => portfolio.Contains(type, ItemTypeSpelling.Comparer))];
        }

        /// <summary>
        /// The types on both levels an admin is told about after the upgrade: none once the structure has no level
        /// above the Team level, since then nothing can read a type twice.
        /// </summary>
        public IReadOnlyList<string> TypesOnBothLevelsIn(OrganisationStructure structure)
            => structure.Holds(LevelId.Portfolio) ? TypesOnBothLevels() : [];

        /// <summary>Puts the type last on the level, unless the level holds it already in any spelling.</summary>
        public MappingEditOutcome Add(LevelId level, ItemTypeName type)
        {
            var held = TypesOn(level).FirstOrDefault(listed => ItemTypeSpelling.AreSame(listed, type.Value));
            if (held is not null)
            {
                return new MappingEditOutcome.AlreadyOnLevel(held);
            }

            return new MappingEditOutcome.Changed(WrittenByAdmin(level, [.. TypesOn(level), type.Value]));
        }

        public MappingEditOutcome Remove(LevelId level, ItemTypeName type)
        {
            if (!Lists(level, type.Value))
            {
                return new MappingEditOutcome.NotOnLevel();
            }

            return new MappingEditOutcome.Changed(WrittenByAdmin(level, [.. TypesOn(level).Where(listed => !ItemTypeSpelling.AreSame(listed, type.Value))]));
        }

        /// <summary>
        /// The lists an admin chose when the connection was created, written on their levels. Taken only while no level
        /// was written by anybody, so lists an admin stored are never replaced.
        /// </summary>
        public MappingEditOutcome StartWith(IEnumerable<(LevelId Level, IReadOnlyList<ItemTypeName> Types)> chosen)
        {
            if (originByLevel.Values.Any(origin => origin != MappingOrigin.CreateDefaults))
            {
                return new MappingEditOutcome.AlreadyStored();
            }

            var started = chosen.Aggregate(this, (mapping, each) => mapping.WrittenByAdmin(each.Level, [.. each.Types.Select(type => type.Value)]));
            return new MappingEditOutcome.Changed(started);
        }

        /// <summary>Takes the source's list on each of the levels, in the source's order and spelling.</summary>
        public MappingCopy CopyFrom(ConnectionMapping source, IReadOnlyCollection<LevelId> levels)
        {
            var copied = this;
            var removed = new List<RemovedType>();
            foreach (var level in levels)
            {
                removed.AddRange(TypesOn(level).Where(type => !source.Lists(level, type)).Select(type => new RemovedType(level, type)));
                copied = copied.WrittenByAdmin(level, source.TypesOn(level));
            }

            // A list that differs only in spelling or order is still rewritten, so only identical lists are the same.
            var isTheSame = levels.All(level => TypesOn(level).SequenceEqual(source.TypesOn(level), StringComparer.Ordinal));
            return new MappingCopy(copied, removed, isTheSame);
        }

        /// <summary>
        /// The share of the level's list a unit ticking these types keeps: the listed types it ticks, in the list's
        /// order and spelling. A unit whose every type is still listed in the list's spelling is unchanged.
        /// </summary>
        public SubsetChange NarrowedSubset(LevelId level, IReadOnlyList<string> subset)
        {
            var kept = TypesOn(level).Where(listed => subset.Contains(listed, ItemTypeSpelling.Comparer)).ToList();
            var dropped = subset.Where(ticked => !Lists(level, ticked)).ToList();
            if (dropped.Count > 0)
            {
                return new SubsetChange.Narrowed(kept, dropped);
            }

            return kept.ToHashSet(StringComparer.Ordinal).SetEquals(subset) ? new SubsetChange.Unchanged() : new SubsetChange.Respelled(kept);
        }

        // Once an admin wrote a level, only an admin decides what it lists; it never goes back to the create defaults.
        private ConnectionMapping WrittenByAdmin(LevelId level, IReadOnlyList<string> types)
        {
            var written = typesByLevel.ToDictionary(each => each.Key, each => each.Value);
            written[level] = types;
            var origins = originByLevel.ToDictionary(each => each.Key, each => each.Value);
            origins[level] = MappingOrigin.WrittenByAdmin;
            return new ConnectionMapping(ConnectionId, written, origins);
        }

        private ConnectionMapping WidenedBy(LevelId level, IEnumerable<string> added)
        {
            var widened = typesByLevel.ToDictionary(each => each.Key, each => each.Value);
            widened[level] = [.. TypesOn(level), .. added];
            return new ConnectionMapping(ConnectionId, widened, originByLevel);
        }

        private static IReadOnlyList<string> OnceEachWhateverTheCase(IEnumerable<string> types)
            => [.. types.Distinct(ItemTypeSpelling.Comparer)];
    }
}
