using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A new connection starts with the types its tracker is known for. The create-connection wizard asks for the
    /// proposal of the chosen tracker, one list per level the tracker fills, and stores the lists the admin kept or
    /// changed in one write after the connection is saved. Connection mapping then shows exactly those lists. The
    /// write is taken only while nothing is stored for the connection, so it never replaces what an admin stored.
    ///
    /// Every scenario runs on a Premium instance that holds four levels, the first start having built them, with one
    /// new connection that has nothing stored yet. The proposal and the write are reached through the mapping port
    /// by name, so a missing capability shows as a failed observation and not as a build error.
    /// </summary>
    [TestFixture]
    public class StartingTypesAtTheServicePortTest
    {
        private const string Fresh = "the new connection";

        private const int SequencesPerPattern = 5;

        private const int FirstSeed = 6750;

        private static readonly string[] TypePool = ["Story", "Bug", "Task", "Epic", "Spike", "Change"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp()
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            var premium = licence.Object;
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => premium);
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        /// <summary>The proposal of a tracker that uses types, level by level from the level where the work is done.</summary>
        [TestCase(WorkTrackingSystems.ServiceNow, "1:Incident", TestName = "ServiceNow_proposes_Incident_on_the_level_where_the_work_is_done_and_no_row_above")]
        [TestCase(WorkTrackingSystems.Jira, "1:Story,Bug|2:Epic|3:|4:", TestName = "Jira_proposes_Story_and_Bug_then_Epic_and_nothing_on_the_higher_levels")]
        [TestCase(WorkTrackingSystems.AzureDevOps, "1:User Story,Bug|2:Feature|3:|4:", TestName = "Azure_DevOps_proposes_User_Story_and_Bug_then_Feature_and_nothing_on_the_higher_levels")]
        public async Task A_tracker_that_uses_types_proposes_its_fixed_list_for_each_level_it_fills(WorkTrackingSystems tracker, string expected)
        {
            await GivenTheInstanceHoldsFourLevels();

            var proposed = await WhenTheProposalIsAskedFor(tracker);

            Assert.That(Describe(proposed), Is.EqualTo(expected),
                $"WHAT: the proposal for {tracker} reads [{Describe(proposed)}], expected [{expected}]. WHY: a new connection is usable at once only when its tracker's own types sit on the levels it fills; "
                + "the create defaults of another tracker block, for example, every ServiceNow board. HOW: answer the fixed list of the tracker for each level it fills, in place order, and nothing above the level right above the leaf.");
        }

        [TestCase(WorkTrackingSystems.Linear, TestName = "Linear_proposes_no_type_on_any_level")]
        [TestCase(WorkTrackingSystems.Csv, TestName = "CSV_proposes_no_type_on_any_level")]
        public async Task A_tracker_without_item_types_proposes_no_type(WorkTrackingSystems tracker)
        {
            await GivenTheInstanceHoldsFourLevels();

            var proposed = await WhenTheProposalIsAskedFor(tracker);

            Assert.That(proposed.SelectMany(level => level.Types), Is.Empty,
                $"WHAT: the proposal for {tracker} lists types [{string.Join(", ", proposed.SelectMany(level => level.Types))}]. WHY: {tracker} reads no item types, so a proposed one would be stored for nothing. HOW: propose an empty list on every level.");
        }

        /// <summary>The lists the admin kept or changed are what Connection mapping shows after the write, not the proposal.</summary>
        [TestCase(WorkTrackingSystems.ServiceNow, "1:Incident", "1:Incident", TestName = "A_ServiceNow_connection_keeping_the_proposal_shows_Incident_on_its_level")]
        [TestCase(WorkTrackingSystems.Jira, "1:Story;2:Initiative;3:", "1:Story|2:Initiative|3:", TestName = "A_Jira_connection_whose_admin_dropped_Bug_changed_Epic_and_emptied_a_level_shows_exactly_those_lists")]
        [TestCase(WorkTrackingSystems.AzureDevOps, "1:User Story,Bug;2:Feature", "1:User Story,Bug|2:Feature|3:|4:", TestName = "An_Azure_DevOps_connection_keeping_the_proposal_shows_it_on_the_levels_it_filled")]
        public async Task Connection_mapping_shows_the_lists_the_admin_kept_or_changed(WorkTrackingSystems tracker, string written, string expected)
        {
            await GivenTheInstanceHoldsFourLevels();
            var connection = await GivenANewConnection(tracker);

            var outcome = await WhenTheWizardStores(connection, await ListsOf(written));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.GetType().Name, Is.EqualTo(nameof(MappingWriteOutcome.Done)),
                $"WHAT: storing [{written}] for a new {tracker} connection answered {outcome}. WHY: a new connection takes the admin's lists once. HOW: store them and answer Done.");
            Assert.That(Describe(await ListsShownFor(connection), expected), Is.EqualTo(expected),
                $"WHAT: Connection mapping shows [{Describe(await ListsShownFor(connection), expected)}] after storing [{written}], expected [{expected}]. "
                + "WHY: the admin chose these lists in the wizard, so they are the mapping, whatever the tracker proposes. HOW: store the chosen lists, not the proposal.");
        }

        /// <summary>Each refused write names its reason and stores nothing, not even the valid lists beside the refused one.</summary>
        [TestCaseSource(nameof(RefusedWrites))]
        public async Task A_refused_starting_write_stores_nothing(RefusedWrite write)
        {
            await GivenTheInstanceHoldsFourLevels();
            var connection = await GivenANewConnection(write.Tracker);
            var before = await ListsShownFor(connection);

            var outcome = await WhenTheWizardStores(connection, await ListsOf(write.Lists, write.NoSuchLevel));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.GetType().Name, Is.EqualTo(write.Answer),
                $"WHAT: {write.Name} answered {outcome}, expected {write.Answer}. WHY: the admin must learn why the lists were not stored. HOW: refuse with {write.Answer}.");
            Assert.That(Describe(await ListsShownFor(connection), "all"), Is.EqualTo(Describe(before, "all")),
                $"WHAT: {write.Name} changed what Connection mapping shows. WHY: a refused write writes nothing. HOW: check every list before storing any.");
        }

        [Test]
        public async Task A_starting_write_for_a_connection_that_does_not_exist_is_refused_as_not_found()
        {
            await GivenTheInstanceHoldsFourLevels();

            var outcome = await WhenTheWizardStores(99999, await ListsOf("1:Story"));

            Assert.That(outcome.GetType().Name, Is.EqualTo(nameof(MappingWriteOutcome.ConnectionNotFound)),
                $"WHAT: storing lists for a connection that does not exist answered {outcome}. WHY: the wizard reloads its connections when one is gone. HOW: answer ConnectionNotFound.");
        }

        /// <summary>
        /// L2: for any sequence of starting writes and admin type edits on one connection, the lists after an admin
        /// edit are never replaced by a starting write, and a connection takes its starting write at most once.
        /// </summary>
        [Test]
        public async Task A_starting_write_never_replaces_lists_an_admin_stored_whatever_the_order_of_writes_and_edits()
        {
            await GivenTheInstanceHoldsFourLevels();
            var patterns = new[] { Pattern.WriteFirst, Pattern.EditsThenWrite, Pattern.WriteTwice, Pattern.Anything };
            var trackers = new[] { WorkTrackingSystems.Jira, WorkTrackingSystems.AzureDevOps, WorkTrackingSystems.ServiceNow, WorkTrackingSystems.Csv };

            for (var index = 0; index < patterns.Length * SequencesPerPattern; index++)
            {
                var seed = FirstSeed + index;
                var run = new SequenceRun(seed, patterns[index % patterns.Length], trackers[index % trackers.Length], index == 0);
                var connection = await GivenANewConnection(run.Tracker, $"{Fresh} {index}");
                run.StartsFrom(await ListsShownFor(connection), (await HeldLevels()).ToDictionary(level => level.Position.Place, level => level.Level));
                await ThenTheSequenceKeepsToItsModel(run, connection);
            }
        }

        private static IEnumerable<TestCaseData> RefusedWrites()
        {
            yield return Refused("storing a list on the level right above the leaf of a ServiceNow connection", WorkTrackingSystems.ServiceNow, "1:Incident;2:Change", nameof(MappingWriteOutcome.LevelNotFilledByConnector));
            yield return Refused("storing lists for a Linear connection", WorkTrackingSystems.Linear, "1:Issue", nameof(MappingWriteOutcome.ConnectorUsesNoItemTypes));
            yield return Refused("storing a blank type beside a valid list on a Jira connection", WorkTrackingSystems.Jira, "1:Story;2:   ", nameof(MappingWriteOutcome.TypeMissing));
            yield return Refused("storing a list on a level the organisation does not hold", WorkTrackingSystems.Jira, "1:Story;99:Epic", nameof(MappingWriteOutcome.LevelNotFound), noSuchLevel: 99);
        }

        private static TestCaseData Refused(string name, WorkTrackingSystems tracker, string lists, string answer, int noSuchLevel = 0)
            => new TestCaseData(new RefusedWrite(name, tracker, lists, answer, noSuchLevel)).SetName($"Refused_when_{name.Replace(' ', '_')}");

        private async Task ThenTheSequenceKeepsToItsModel(SequenceRun run, int connection)
        {
            for (var step = 0; step < run.Length; step++)
            {
                var command = run.Next();
                var version = await VersionOf(connection);
                if (command.Kind == CommandKind.Write)
                {
                    var outcome = await WhenTheWizardStores(connection, command.Lists);
                    var isDone = outcome.GetType().Name == nameof(MappingWriteOutcome.Done);
                    Assert.That(isDone, Is.EqualTo(command.WriteIsTaken),
                        $"WHAT: the starting write at step {step} answered {outcome} where taken is {command.WriteIsTaken}. WHY: it is taken only while nothing is stored for the connection. HOW: refuse it once an admin or an earlier write stored lists. {run.Trace()}");
                }
                else if (command.Kind == CommandKind.Add)
                {
                    await AdminAdds(connection, command.Level, command.Type, version);
                }
                else
                {
                    await AdminRemoves(connection, command.Level, command.Type, version);
                }

                run.Apply(command);
                var shown = await ListsShownFor(connection);
                Assert.That(Describe(shown, run.ModelDescription()), Is.EqualTo(run.ModelDescription()),
                    $"WHAT: after step {step} Connection mapping shows [{Describe(shown, run.ModelDescription())}], the model says [{run.ModelDescription()}]. WHY: lists an admin stored are never replaced by a starting write, and the starting write is taken once. "
                    + $"HOW: take the starting write only while nothing is stored. {run.Trace()}");
            }
        }

        private async Task GivenTheInstanceHoldsFourLevels()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            }

            using (var scope = harness.NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            for (var place = (await HeldLevels()).Count + 1; place <= 4; place++)
            {
                using var scope = harness.NewScope();
                var answer = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                    .AddLevelOnTop(new LevelNames($"Layer {place}", $"Layers {place}", $"Goal {place}", $"Goals {place}"));
                Assert.That(answer.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)), $"Setting up the scenario: adding the level on place {place} answered {answer}.");
            }
        }

        private async Task<int> GivenANewConnection(WorkTrackingSystems tracker, string name = Fresh)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(tracker);
            connection.Name = name;
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<IReadOnlyList<ProposalRow>> WhenTheProposalIsAskedFor(WorkTrackingSystems tracker)
        {
            var places = await PlacesOfLevels();
            var method = PortMethod("Proposals");
            var argument = method.GetParameters()[0].ParameterType == typeof(string) ? tracker.ToString() : (object)tracker;
            using var scope = harness.NewScope();
            var answer = await Await(method.Invoke(scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>(), [argument]));
            Assert.That(answer, Is.InstanceOf<System.Collections.IEnumerable>(),
                $"WHAT: the proposal for {tracker} answered {answer ?? "nothing"}. WHY: the wizard shows one row per proposed level. HOW: answer a list of levels with their proposed types.");
            return [.. ((System.Collections.IEnumerable)answer!).Cast<object>().Select(row => RowOf(row, places)).OrderBy(row => row.Place)];
        }

        private async Task<MappingWriteOutcome> WhenTheWizardStores(int connection, IReadOnlyList<(LevelId Level, string[] Types)> lists)
        {
            var method = PortMethod("SetStartingTypes");
            var itemType = method.GetParameters()[1].ParameterType.GetGenericArguments().Single();
            var constructor = itemType.GetConstructors().Single();
            var items = Array.CreateInstance(itemType, lists.Count);
            for (var at = 0; at < lists.Count; at++)
            {
                items.SetValue(constructor.Invoke([lists[at].Level, (IReadOnlyList<string>)lists[at].Types]), at);
            }

            using var scope = harness.NewScope();
            var answer = await Await(method.Invoke(scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>(), [connection, items]));
            Assert.That(answer, Is.InstanceOf<MappingWriteOutcome>(), $"WHAT: storing starting types answered {answer ?? "nothing"}. WHY: every mapping write answers its outcome. HOW: answer a MappingWriteOutcome.");
            return (MappingWriteOutcome)answer!;
        }

        private async Task AdminAdds(int connection, LevelId level, string type, string version)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Add(connection, level, type, version);
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(), $"Setting up the scenario: the admin's add of {type} answered {outcome}.");
        }

        private async Task AdminRemoves(int connection, LevelId level, string type, string version)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Remove(connection, level, type, version, []);
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(), $"Setting up the scenario: the admin's removal of {type} answered {outcome}.");
        }

        private async Task<IReadOnlyDictionary<int, string[]>> ListsShownFor(int connection)
        {
            var places = await PlacesOfLevels();
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(connection);
            Assert.That(read, Is.InstanceOf<MappingRead.Found>(), $"WHAT: reading the mapping of connection {connection} answered {read}. WHY: Connection mapping shows every connection. HOW: answer the stored mapping, or the create defaults.");
            return ((MappingRead.Found)read).Mapping.Levels.ToDictionary(level => places[level.Level], level => level.Types.Select(type => type.Name).ToArray());
        }

        private async Task<string> VersionOf(int connection)
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(connection);
            return ((MappingRead.Found)read).Mapping.Version;
        }

        /// <summary>Lists written as "place:type,type;place:type", a place the organisation does not hold being 99.</summary>
        private async Task<IReadOnlyList<(LevelId Level, string[] Types)>> ListsOf(string written, int noSuchLevel = 0)
        {
            var levels = await HeldLevels();
            var missing = LevelId.FromNumber(levels.Max(level => level.Level.ToNumber()) + 100);
            return [.. written.Split(';').Select(part =>
            {
                var halves = part.Split(':');
                var place = int.Parse(halves[0], System.Globalization.CultureInfo.InvariantCulture);
                var level = place == noSuchLevel ? missing : levels.Single(held => held.Position.Place == place).Level;
                return (level, halves[1].Length == 0 ? [] : halves[1].Split(','));
            })];
        }

        private async Task<IReadOnlyDictionary<LevelId, int>> PlacesOfLevels()
            => (await HeldLevels()).ToDictionary(level => level.Level, level => level.Position.Place);

        private async Task<IReadOnlyList<LevelView>> HeldLevels()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            Assert.That(read, Is.InstanceOf<StructureRead.Migrated>(), $"Setting up the scenario: the levels are built at the first start, but the structure read {read}.");
            return [.. ((StructureRead.Migrated)read).Structure.Levels.OrderBy(level => level.Position)];
        }

        private static string Describe(IReadOnlyList<ProposalRow> rows) => string.Join("|", rows.Select(row => $"{row.Place}:{string.Join(",", row.Types)}"));

        /// <summary>The lists shown for the places the expectation names, or for every place shown when it says all.</summary>
        private static string Describe(IReadOnlyDictionary<int, string[]> shown, string expected)
        {
            var places = expected == "all" ? [.. shown.Keys.Order()] : expected.Split('|').Select(part => int.Parse(part.Split(':')[0], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return string.Join("|", places.Select(place => $"{place}:{string.Join(",", shown.GetValueOrDefault(place, []))}"));
        }

        private static MethodInfo PortMethod(string name)
        {
            var method = typeof(IConnectionMappingAdministration).GetMethod(name);
            Assert.That(method, Is.Not.Null,
                $"WHAT: the connection mapping port offers no {name}. WHY: the wizard proposes and stores starting types through it. HOW: add {name} to the port with the tracker (proposals) or the connection and its lists (storing).");
            return method!;
        }

        private static async Task<object?> Await(object? result)
        {
            if (result is not Task task)
            {
                return result;
            }

            await task;
            return task.GetType().IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
        }

        private static ProposalRow RowOf(object row, IReadOnlyDictionary<LevelId, int> places)
        {
            var level = (LevelId)row.GetType().GetProperty("Level")!.GetValue(row)!;
            var types = ((System.Collections.IEnumerable)row.GetType().GetProperty("Types")!.GetValue(row)!).Cast<string>().ToArray();
            return new ProposalRow(places[level], types);
        }

        public sealed record ProposalRow(int Place, string[] Types);

        public sealed record RefusedWrite(string Name, WorkTrackingSystems Tracker, string Lists, string Answer, int NoSuchLevel)
        {
            public override string ToString() => Name;
        }

        private enum Pattern
        {
            WriteFirst,
            EditsThenWrite,
            WriteTwice,
            Anything,
        }

        private enum CommandKind
        {
            Write,
            Add,
            Remove,
        }

        private sealed record Command(CommandKind Kind, LevelId Level, string Type, IReadOnlyList<(LevelId Level, string[] Types)> Lists, bool WriteIsTaken);

        /// <summary>
        /// One generated sequence and the pure model of what Connection mapping must show: a dictionary of lists that only
        /// the first starting write and the admin's edits change. The seed is printed in every failure so it replays.
        /// </summary>
        private sealed class SequenceRun
        {
            private readonly Random random;
            private readonly Pattern pattern;
            private readonly List<string> trace = [];
            private readonly Dictionary<LevelId, List<string>> lists = [];
            private readonly List<LevelId> reach = [];
            private readonly Dictionary<LevelId, int> places = [];
            private int issued;
            private bool stored;

            public SequenceRun(int seed, Pattern pattern, WorkTrackingSystems tracker, bool longest)
            {
                random = new Random(seed);
                this.pattern = pattern;
                Tracker = tracker;
                Seed = seed;
                Length = longest ? 8 : Math.Max(random.Next(1, 9), pattern switch { Pattern.WriteFirst => 1, Pattern.EditsThenWrite => 2 + (seed % 3), Pattern.WriteTwice => 2, _ => 1 });
            }

            public WorkTrackingSystems Tracker { get; }

            public int Seed { get; }

            public int Length { get; }

            public void StartsFrom(IReadOnlyDictionary<int, string[]> shown, Dictionary<int, LevelId> levelOfPlace)
            {
                // ServiceNow fills only the leaf level, so a write or an add on any other level is refused and never generated.
                foreach (var (place, types) in shown.Where(pair => Tracker != WorkTrackingSystems.ServiceNow || pair.Key == 1).OrderBy(pair => pair.Key))
                {
                    var level = levelOfPlace[place];
                    reach.Add(level);
                    places[level] = place;
                    lists[level] = [.. types];
                }
            }

            public string Trace() => $"Seed {Seed}, {Tracker}, steps: {string.Join("; ", trace)}.";

            public string ModelDescription() => string.Join("|", reach.Select(level => $"{places[level]}:{string.Join(",", lists[level])}"));

            public Command Next()
            {
                var kind = ForcedKind() ?? (CommandKind)random.Next(3);
                var command = kind switch
                {
                    CommandKind.Add when AddableLevels().Count > 0 => AnAdd(),
                    CommandKind.Remove when RemovableLevels().Count > 0 => ARemove(),
                    _ => AWrite(),
                };
                issued++;
                trace.Add($"{command.Kind} {(command.Kind == CommandKind.Write ? string.Join(",", command.Lists.Select(list => $"[{string.Join(",", list.Types)}]")) : command.Type)}");
                return command;
            }

            public void Apply(Command command)
            {
                switch (command.Kind)
                {
                    case CommandKind.Write when command.WriteIsTaken:
                        foreach (var (level, types) in command.Lists)
                        {
                            lists[level] = [.. types];
                        }

                        stored = true;
                        break;
                    case CommandKind.Add:
                        lists[command.Level].Add(command.Type);
                        stored = true;
                        break;
                    case CommandKind.Remove:
                        lists[command.Level].Remove(command.Type);
                        stored = true;
                        break;
                }
            }

            private CommandKind? ForcedKind() => pattern switch
            {
                Pattern.WriteFirst when issued == 0 => CommandKind.Write,
                Pattern.EditsThenWrite when issued < 1 + (Seed % 3) => CommandKind.Add,
                Pattern.EditsThenWrite when issued == 1 + (Seed % 3) => CommandKind.Write,
                Pattern.WriteTwice when issued < 2 => CommandKind.Write,
                _ => null,
            };

            private List<LevelId> AddableLevels() => [.. reach.Where(level => TypePool.Any(type => !lists[level].Contains(type)))];

            private List<LevelId> RemovableLevels() => [.. reach.Where(level => lists[level].Count >= 2)];

            private Command AnAdd()
            {
                var level = Pick(AddableLevels());
                var type = Pick([.. TypePool.Where(candidate => !lists[level].Contains(candidate))]);
                return new Command(CommandKind.Add, level, type, [], false);
            }

            private Command ARemove()
            {
                var level = Pick(RemovableLevels());
                return new Command(CommandKind.Remove, level, Pick(lists[level]), [], false);
            }

            private Command AWrite()
            {
                var written = reach.Select(level => (level, types: TypePool.OrderBy(_ => random.Next()).Take(random.Next(0, 5)).ToArray())).ToList();
                return new Command(CommandKind.Write, reach[0], string.Empty, written, !stored);
            }

            private T Pick<T>(List<T> from) => from[random.Next(from.Count)];
        }
    }
}
