using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// What a System Admin learns after the upgrade: each unit that reads no item types and so is not refreshed, and
    /// each item type a connection lists on both levels. A unit's line leaves once a type is ticked on it and cannot
    /// be dismissed; a type line is dismissed once for every admin, whatever the case it is dismissed in.
    ///
    /// The installation is the upgrade fixture's (a Jira Team and a Jira Portfolio that both read Epic, an Azure
    /// DevOps Portfolio reading Epic that no Azure DevOps Team reads) with one more Jira Team, Roadmap Crew, that
    /// reads no types; this release then starts and builds the levels and the mappings from the units.
    /// </summary>
    [TestFixture]
    public class UpgradeNotesTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string AzureDevOps = "dev.azure.com/letpeoplework";

        private const string RoadmapCrew = "Roadmap Crew";

        private const int Seed = 6503;

        private const int Cases = 200;

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly string[] TypePool = ["Bug", "Epic", "Feature", "Initiative", "Story", "Task"];

        private static readonly string[] UnitNames = ["Atlas", "Beacon", "Comet", "Delta", "Ember"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp()
        {
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task An_admin_learns_which_unit_reads_no_types_and_which_type_a_connection_lists_on_both_levels()
        {
            await GivenAnUpgradedInstallationWhereRoadmapCrewReadsNoTypes();

            var notes = await WhenTheUpgradeNotesAreRead();

            ThenTheNotesAre(notes,
                needsAType: [$"team {RoadmapCrewId()} {RoadmapCrew} on {Jira}"],
                typesOnBothLevels: [$"Epic on {Jira}"]);
        }

        [Test]
        public async Task A_type_line_dismissed_in_another_case_is_gone_for_every_admin_and_the_unit_that_reads_no_types_stays()
        {
            await GivenAnUpgradedInstallationWhereRoadmapCrewReadsNoTypes();

            var outcome = await WhenATypeIsDismissed(Jira, "epic");

            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(),
                $"Dismissing Epic on {Jira} as 'epic' answered {outcome}. The type sits on both levels of that connection in the mapping's "
                + "spelling Epic; a dismissal names the same pair whatever its case, so it must be done.");
            ThenTheNotesAre(await WhenTheUpgradeNotesAreRead(),
                needsAType: [$"team {RoadmapCrewId()} {RoadmapCrew} on {Jira}"],
                typesOnBothLevels: []);
        }

        [Test]
        public async Task A_unit_that_reads_no_types_leaves_the_notes_once_a_type_is_ticked_on_it()
        {
            await GivenAnUpgradedInstallationWhereRoadmapCrewReadsNoTypes();

            var saved = await WhenATypeIsTickedOnRoadmapCrew("Bug");

            Assert.That(saved, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(),
                $"Ticking Bug on {RoadmapCrew} answered {saved}; Bug is listed on the Team level of {Jira}, so the save must go through.");
            ThenTheNotesAre(await WhenTheUpgradeNotesAreRead(),
                needsAType: [],
                typesOnBothLevels: [$"Epic on {Jira}"]);
        }

        [Test]
        public async Task A_type_that_is_not_on_both_levels_of_the_connection_cannot_be_dismissed_and_nothing_is_stored()
        {
            await GivenAnUpgradedInstallationWhereRoadmapCrewReadsNoTypes();

            var outcome = await WhenATypeIsDismissed(AzureDevOps, "Epic");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NotFound>(),
                    $"Dismissing Epic on {AzureDevOps} answered {outcome}. There only the Portfolio level lists Epic, so there is no such line "
                    + "to dismiss and the dismissal must be refused as not found.");
                Assert.That(StoredDismissals(), Is.Zero,
                    "A refused dismissal must store nothing, or the type would stay hidden once it later lands on both levels.");
            }

            ThenTheNotesAre(await WhenTheUpgradeNotesAreRead(),
                needsAType: [$"team {RoadmapCrewId()} {RoadmapCrew} on {Jira}"],
                typesOnBothLevels: [$"Epic on {Jira}"]);
        }

        /// <summary>L4: dismissing a pair twice equals dismissing it once, also when the second names it in another case.</summary>
        [TestCase("Epic", "Epic")]
        [TestCase("Epic", "EPIC")]
        public async Task Dismissing_a_type_line_twice_is_the_same_as_dismissing_it_once(string first, string second)
        {
            await GivenAnUpgradedInstallationWhereRoadmapCrewReadsNoTypes();
            var firstOutcome = await WhenATypeIsDismissed(Jira, first);

            var secondOutcome = await WhenATypeIsDismissed(Jira, second);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(firstOutcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"Dismissing '{first}' on {Jira} answered {firstOutcome}.");
            Assert.That(secondOutcome, Is.InstanceOf<LevelWriteOutcome.Done>(),
                $"Dismissing '{second}' on {Jira} after '{first}' answered {secondOutcome}. A second dismissal of the same line changes nothing "
                + "and must answer done, so an admin who clicks twice, or two admins at once, see no error.");
            Assert.That(StoredDismissals(), Is.EqualTo(1),
                $"Dismissing '{first}' then '{second}' on {Jira} stored {StoredDismissals()} dismissals. They name one line, ignoring case, so "
                + "exactly one must be stored.");
        }

        /// <summary>
        /// L3: the type lines are the union over connections of the types on both levels minus the dismissed pairs,
        /// ignoring case, and the needs-a-type lines are the units marked as reading no types.
        /// </summary>
        [TestCaseSource(nameof(Installations))]
        public async Task The_notes_name_exactly_the_undismissed_types_on_both_levels_and_the_units_that_read_no_types(NotesCase example)
        {
            await GivenTheApplicationHasStarted();
            var connections = GivenTheConnectionsAndUnitsOf(example);
            await GivenTheMappingsOf(example, connections);
            var dismissals = await GivenTheDismissalsOf(example, connections);

            var notes = await WhenTheUpgradeNotesAreRead();

            ThenEachDismissalWasAnsweredByWhetherItsLineExists(example, dismissals);
            ThenTheNotesMatchTheReference(example, notes);
        }

        private static IEnumerable<TestCaseData> Installations()
        {
            // The first case pins the two shapes a careless derivation gets wrong: Epic on both levels of one connection
            // and on one level of another, and a dismissal of that Epic spelled in another case than the mapping's.
            var pinned = new NotesCase(
                [
                    new ConnectionCase("alpha.example", ["Epic", "Story"], ["EPIC"]),
                    new ConnectionCase("bravo.example", ["epic"], ["Epic", "story"]),
                    new ConnectionCase("charlie.example", ["Story"], ["Epic"]),
                ],
                [new UnitCase("Atlas", IsTeam: true, Connection: 0, NeedsItemTypes: true), new UnitCase("Beacon", IsTeam: false, Connection: 1, NeedsItemTypes: false)],
                [new DismissalCase(0, "ePiC")]);
            yield return new TestCaseData(pinned).SetArgDisplayNames($"seed {Seed} case 0: {pinned}");

            var random = new Random(Seed);
            for (var number = 1; number < Cases; number++)
            {
                var example = ARandomCase(random);
                yield return new TestCaseData(example).SetArgDisplayNames($"seed {Seed} case {number}: {example}");
            }
        }

        private static NotesCase ARandomCase(Random random)
        {
            var connections = Enumerable.Range(0, random.Next(1, 4))
                .Select(index => new ConnectionCase($"{(char)('a' + index)}-tracker.example", SomeTypes(random), SomeTypes(random)))
                .ToList();
            var units = UnitNames.Take(random.Next(0, 6))
                .Select(name => new UnitCase(name, IsTeam: random.Next(2) == 0, Connection: random.Next(connections.Count), NeedsItemTypes: random.Next(2) == 0))
                .ToList();
            var dismissals = connections
                .SelectMany((_, index) => TypePool.Select(type => new DismissalCase(index, InRandomCase(type, random))))
                .Where(_ => random.Next(4) == 0)
                .ToList();
            return new NotesCase(connections, units, dismissals);
        }

        private static List<string> SomeTypes(Random random)
            => [.. TypePool.OrderBy(_ => random.Next()).Take(random.Next(0, 5)).Select(type => InRandomCase(type, random))];

        private static string InRandomCase(string type, Random random)
            => new([.. type.Select(letter => random.Next(2) == 0 ? char.ToUpperInvariant(letter) : char.ToLowerInvariant(letter))]);

        // --- Given ---

        private async Task GivenAnUpgradedInstallationWhereRoadmapCrewReadsNoTypes()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = dbContext.WorkTrackingSystemConnections.Single(connection => connection.Name == Jira);
                dbContext.Teams.Add(new Team
                {
                    Name = RoadmapCrew,
                    WorkTrackingSystemConnectionId = jira.Id,
                    DataRetrievalValue = "project = ROAD",
                    WorkItemTypes = [],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                    ThroughputHistory = 30,
                });
                dbContext.SaveChanges();
            }

            await GivenTheApplicationHasStarted();
        }

        private async Task GivenTheApplicationHasStarted()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private List<int> GivenTheConnectionsAndUnitsOf(NotesCase example)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connections = example.Connections.Select(connection =>
            {
                var stored = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                    .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
                stored.Name = connection.Name;
                return stored;
            }).ToList();
            dbContext.WorkTrackingSystemConnections.AddRange(connections);
            dbContext.SaveChanges();

            foreach (var unit in example.Units)
            {
                List<string> types = unit.NeedsItemTypes ? [] : ["Bug"];
                var connectionId = connections[unit.Connection].Id;
                if (unit.IsTeam)
                {
                    dbContext.Teams.Add(new Team
                    {
                        Name = unit.Name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = ANY",
                        WorkItemTypes = types, NeedsItemTypes = unit.NeedsItemTypes,
                        ToDoStates = ["To Do"], DoingStates = ["In Progress"], DoneStates = ["Done"], ThroughputHistory = 30,
                    });
                }
                else
                {
                    dbContext.Portfolios.Add(new Portfolio
                    {
                        Name = unit.Name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = ANY",
                        WorkItemTypes = types, NeedsItemTypes = unit.NeedsItemTypes,
                        ToDoStates = ["To Do"], DoingStates = ["In Progress"], DoneStates = ["Done"],
                    });
                }
            }

            dbContext.SaveChanges();
            return [.. connections.Select(connection => connection.Id)];
        }

        private async Task GivenTheMappingsOf(NotesCase example, List<int> connections)
        {
            using var scope = harness.NewScope();
            var store = scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>();
            for (var index = 0; index < example.Connections.Count; index++)
            {
                var connection = example.Connections[index];
                await store.Save(ConnectionMapping.From(connections[index], new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = connection.TeamTypes,
                    [LevelId.Portfolio] = connection.PortfolioTypes,
                }), CancellationToken.None);
            }
        }

        private async Task<List<LevelWriteOutcome>> GivenTheDismissalsOf(NotesCase example, List<int> connections)
        {
            var outcomes = new List<LevelWriteOutcome>();
            foreach (var dismissal in example.Dismissals)
            {
                using var scope = harness.NewScope();
                outcomes.Add(await scope.ServiceProvider.GetRequiredService<IUpgradeNoteDismissal>()
                    .DismissTypeOnBothLevels(connections[dismissal.Connection], dismissal.Type));
            }

            return outcomes;
        }

        // --- When ---

        private async Task<NotesRead> WhenTheUpgradeNotesAreRead()
        {
            using var scope = harness.NewScope();
            var notes = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().UpgradeNotes(CancellationToken.None);
            return new NotesRead(
                [.. notes.NeedsItemTypes.Select(line => $"{$"{line.Level}".ToLowerInvariant()} {line.UnitId} {line.UnitName} on {line.ConnectionName}")],
                [.. notes.TypesOnBothLevels.Select(line => $"{line.Type} on {line.ConnectionName}")]);
        }

        private async Task<LevelWriteOutcome> WhenATypeIsDismissed(string connectionName, string type)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(each => each.Name == connectionName);
            return await scope.ServiceProvider.GetRequiredService<IUpgradeNoteDismissal>().DismissTypeOnBothLevels(connection.Id, type);
        }

        private async Task<UnitSaveOutcome> WhenATypeIsTickedOnRoadmapCrew(string type)
        {
            var roadmapCrew = RoadmapCrewId();
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(roadmapCrew, team => team.WorkItemTypes = [type], CancellationToken.None);
        }

        // --- Then ---

        private static void ThenTheNotesAre(NotesRead notes, string[] needsAType, string[] typesOnBothLevels)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(notes.NeedsAType, Is.EqualTo(needsAType),
                $"The notes name the units that read no types as [{string.Join("; ", notes.NeedsAType)}], expected [{string.Join("; ", needsAType)}]. "
                + "Such a unit is not refreshed, so its line must show until a type is ticked on it, and only then leave; no dismissal hides it.");
            Assert.That(notes.TypesOnBothLevels, Is.EqualTo(typesOnBothLevels),
                $"The notes name the types on both levels as [{string.Join("; ", notes.TypesOnBothLevels)}], expected [{string.Join("; ", typesOnBothLevels)}]. "
                + "A type a connection lists for both levels shows, in the mapping's spelling, until an admin dismisses it for everyone.");
        }

        private static void ThenEachDismissalWasAnsweredByWhetherItsLineExists(NotesCase example, List<LevelWriteOutcome> outcomes)
        {
            for (var index = 0; index < example.Dismissals.Count; index++)
            {
                var dismissal = example.Dismissals[index];
                var exists = example.Connections[dismissal.Connection].OnBothLevelsUpperCased().Contains(dismissal.Type.ToUpperInvariant());
                Assert.That(outcomes[index], exists ? Is.InstanceOf<LevelWriteOutcome.Done>() : Is.InstanceOf<LevelWriteOutcome.NotFound>(),
                    $"For {example}, dismissing '{dismissal.Type}' on {example.Connections[dismissal.Connection].Name} answered {outcomes[index]}. "
                    + (exists ? "The type is on both levels there, ignoring case, so the dismissal must be done."
                              : "The type is not on both levels there, so there is no line to dismiss and it must be refused as not found."));
            }
        }

        private static void ThenTheNotesMatchTheReference(NotesCase example, NotesRead notes)
        {
            var expectedNeedsAType = example.Units
                .Where(unit => unit.NeedsItemTypes)
                .OrderBy(unit => example.Connections[unit.Connection].Name, StringComparer.Ordinal)
                .ThenBy(unit => unit.Name, StringComparer.Ordinal)
                .Select(unit => $"{(unit.IsTeam ? "team" : "portfolio")} {unit.Name} on {example.Connections[unit.Connection].Name}")
                .ToList();
            var readNeedsAType = notes.NeedsAType.Select(line => line.Split(' ')).Select(parts => string.Join(' ', parts.Take(1).Concat(parts.Skip(2)))).ToList();

            var expectedTypes = example.Connections
                .SelectMany(connection => connection.OnBothLevelsInTeamSpelling()
                    .Where(type => !example.DismissedUpperCasedOn(connection).Contains(type.ToUpperInvariant()))
                    .Select(type => $"{type} on {connection.Name}"))
                .ToList();
            var connectionsInOrder = notes.TypesOnBothLevels.Select(line => line[(line.IndexOf(" on ", StringComparison.Ordinal) + 4)..]).ToList();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(readNeedsAType, Is.EqualTo(expectedNeedsAType),
                $"For {example} the units that read no types are named [{string.Join("; ", readNeedsAType)}], expected [{string.Join("; ", expectedNeedsAType)}] "
                + "ordered by connection and name. Every unit marked as reading no types, on either level, gets exactly one line, and a dismissal hides none.");
            Assert.That(notes.TypesOnBothLevels, Is.EquivalentTo(expectedTypes),
                $"For {example} the types on both levels are named [{string.Join("; ", notes.TypesOnBothLevels)}], expected [{string.Join("; ", expectedTypes)}]. "
                + "Each connection's types on both levels show minus the pairs dismissed on that connection, ignoring case; a dismissal on one connection hides nothing on another.");
            Assert.That(connectionsInOrder, Is.Ordered.Using((IComparer<string>)StringComparer.Ordinal),
                $"For {example} the type lines come in the connection order [{string.Join("; ", connectionsInOrder)}]; they must be ordered by connection name.");
        }

        // --- Reading ---

        private int RoadmapCrewId()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(team => team.Name == RoadmapCrew).Id;
        }

        private int StoredDismissals()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS \"Value\" FROM \"UpgradeNoteDismissals\"")
                .AsEnumerable()
                .Single();
        }

        private sealed record NotesRead(IReadOnlyList<string> NeedsAType, IReadOnlyList<string> TypesOnBothLevels);

        public sealed record ConnectionCase(string Name, List<string> TeamTypes, List<string> PortfolioTypes)
        {
            public List<string> OnBothLevelsInTeamSpelling()
                => [.. TeamTypes.Where(type => PortfolioTypes.Select(each => each.ToUpperInvariant()).Contains(type.ToUpperInvariant()))];

            public HashSet<string> OnBothLevelsUpperCased()
                => [.. TeamTypes.Select(type => type.ToUpperInvariant()).Intersect(PortfolioTypes.Select(type => type.ToUpperInvariant()))];

            public override string ToString() => $"{Name} Team [{string.Join(", ", TeamTypes)}] Portfolio [{string.Join(", ", PortfolioTypes)}]";
        }

        public sealed record UnitCase(string Name, bool IsTeam, int Connection, bool NeedsItemTypes)
        {
            public override string ToString() => $"{(IsTeam ? "Team" : "Portfolio")} {Name} on {Connection}{(NeedsItemTypes ? " reads no types" : string.Empty)}";
        }

        public sealed record DismissalCase(int Connection, string Type)
        {
            public override string ToString() => $"'{Type}' on {Connection}";
        }

        public sealed record NotesCase(IReadOnlyList<ConnectionCase> Connections, IReadOnlyList<UnitCase> Units, IReadOnlyList<DismissalCase> Dismissals)
        {
            public HashSet<string> DismissedUpperCasedOn(ConnectionCase connection)
            {
                var index = Connections.ToList().IndexOf(connection);
                return [.. Dismissals.Where(dismissal => dismissal.Connection == index).Select(dismissal => dismissal.Type.ToUpperInvariant())];
            }

            public override string ToString()
                => $"connections [{string.Join("; ", Connections.Select((connection, index) => $"{index}: {connection}"))}], "
                   + $"units [{string.Join("; ", Units)}], dismissals [{string.Join("; ", Dismissals)}]";
        }
    }
}
