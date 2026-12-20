using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// What the first upgrade writes, worked out from plain values only: the two levels named from Terminology, and
    /// for each connection that has units, the types per level its units there read.
    /// </summary>
    public sealed class OrganisationStructureMigrationPlan
    {
        internal OrganisationStructureMigrationPlan(IReadOnlyList<PlannedLevel> levels, IReadOnlyList<PlannedMapping> mappings, IReadOnlyList<PlannedSubset> subsets)
        {
            Levels = levels;
            Mappings = mappings;
            Subsets = subsets;
        }

        public IReadOnlyList<PlannedLevel> Levels { get; }

        public IReadOnlyList<PlannedMapping> Mappings { get; }

        /// <summary>Every unit's types in its connection's spelling, and which Jira, Azure DevOps or CSV units have none.</summary>
        public IReadOnlyList<PlannedSubset> Subsets { get; }

        internal OrganisationStructure TheStructure()
            => new([.. Levels.Select(level => new Level(level.Id, level.Ordinal, level.UnitName, level.ItemName))]);

        internal PlannedSubset? SubsetOf(Unit unit)
            => Subsets.FirstOrDefault(subset => subset.Unit == PlannedSubset.UnitOf(unit));

        internal IEnumerable<ConnectionMapping> TheConnectionMappings()
            => MappingsOf(Mappings).Values;

        public static OrganisationStructureMigrationPlan From(
            IReadOnlyList<Team> teams,
            IReadOnlyList<Portfolio> portfolios,
            IReadOnlyList<WorkTrackingSystemConnection> connections,
            TerminologyWords words)
        {
            var structure = words.SeedTheStructure();
            var levels = structure.Levels
                .Select(level => new PlannedLevel(level.Id, level.Ordinal, level.UnitName, level.ItemName))
                .ToList();

            var mappings = connections
                .Where(connection => OnConnection(teams, connection).Count != 0 || OnConnection(portfolios, connection).Count != 0)
                .SelectMany(connection => new[]
                {
                    MappingOf(connection, LevelId.Team, OnConnection(teams, connection), structure),
                    MappingOf(connection, LevelId.Portfolio, OnConnection(portfolios, connection), structure),
                }.OfType<PlannedMapping>())
                .ToList();

            var connectionMappings = MappingsOf(mappings);
            var trackers = connections.ToDictionary(connection => connection.Id, connection => connection.WorkTrackingSystem);

            var subsets = teams.Cast<Unit>().Concat(portfolios)
                .Where(unit => connectionMappings.ContainsKey(unit.WorkTrackingSystemConnectionId))
                .Select(unit => PlannedSubset.Within(connectionMappings[unit.WorkTrackingSystemConnectionId], unit, trackers[unit.WorkTrackingSystemConnectionId]))
                .ToList();

            return new OrganisationStructureMigrationPlan(levels, mappings, subsets);
        }

        private static Dictionary<int, ConnectionMapping> MappingsOf(IEnumerable<PlannedMapping> mappings)
            => mappings
                .GroupBy(mapping => mapping.ConnectionId)
                .ToDictionary(connection => connection.Key, connection => ConnectionMapping.From(
                    connection.Key,
                    connection.ToDictionary(mapping => mapping.Level, mapping => mapping.Types),
                    connection.ToDictionary(mapping => mapping.Level, mapping => mapping.Origin)));

        private static List<Unit> OnConnection(IEnumerable<Unit> units, WorkTrackingSystemConnection connection)
            => [.. units.Where(unit => unit.WorkTrackingSystemConnectionId == connection.Id).OrderBy(unit => unit.Id)];

        // A level no unit of the connection reads gets the create defaults, and none on a level the tracker cannot fill.
        private static PlannedMapping? MappingOf(WorkTrackingSystemConnection connection, LevelId level, List<Unit> unitsByNumber, OrganisationStructure structure)
        {
            if (unitsByNumber.Count == 0)
            {
                var defaults = LevelsInReach.Of(structure, connection.WorkTrackingSystem).CreateDefaultsOf(connection);
                return defaults.MappedLevels.Contains(level) ? new PlannedMapping(connection.Id, level, defaults.TypesOn(level), MappingOrigin.CreateDefaults) : null;
            }

            return new PlannedMapping(connection.Id, level, TypesReadBy(unitsByNumber), MappingOrigin.FilledFromUnits);
        }

        // Each type is listed once whatever the case, in the order it first appears going through the units by
        // number, spelled as most units spell it; a tie goes to the spelling the lowest-numbered unit uses.
        private static List<string> TypesReadBy(List<Unit> unitsByNumber)
        {
            var spellingsInOrder = unitsByNumber
                .SelectMany(unit => unit.WorkItemTypes.Distinct(StringComparer.Ordinal))
                .ToList();

            return [.. spellingsInOrder
                .GroupBy(spelling => spelling, StringComparer.OrdinalIgnoreCase)
                .Select(sameType => sameType
                    .GroupBy(spelling => spelling, StringComparer.Ordinal)
                    .Select(spelling => (Spelling: spelling.Key, Units: spelling.Count(), FirstUse: spellingsInOrder.IndexOf(spelling.Key)))
                    .OrderByDescending(spelling => spelling.Units)
                    .ThenBy(spelling => spelling.FirstUse)
                    .First()
                    .Spelling)];
        }
    }
}
