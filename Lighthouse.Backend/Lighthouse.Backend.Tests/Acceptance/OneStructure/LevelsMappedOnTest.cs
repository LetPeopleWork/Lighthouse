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
    /// An admin sees which level needs setting up. For every level the organisation holds, the read side names the
    /// connections that map it: the connection's tracker fills the level, and the tracker either reads no item
    /// types or the connection lists at least one type on that level. A level no connection maps lists no name, so
    /// the Levels table can mark it as not set up yet.
    ///
    /// Every scenario runs on a Premium instance that holds four levels, the first start having built them. The
    /// answer is reached through the read-side port by name, so a missing capability shows as a failed observation
    /// and not as a build error.
    /// </summary>
    [TestFixture]
    public class LevelsMappedOnTest
    {
        private const int Worlds = 8;

        private const int FirstSeed = 6750;

        private static readonly string[] OnlyJiraProd = ["Jira prod"];

        private static readonly string[] TypePool = ["Story", "Bug", "Task", "Epic", "Spike", "Change"];

        private ServicePortHarness? harness;

        [TearDown]
        public void TearDown() => harness?.Dispose();

        [Test]
        public async Task A_level_no_connection_lists_a_type_on_names_no_connection_while_the_level_one_connection_maps_names_it()
        {
            await GivenAnInstanceHoldingFourLevels();
            await GivenAConnection("Jira prod", WorkTrackingSystems.Jira, "1:Story;2:");

            var named = await WhenTheLevelsAreAskedWhichConnectionsMapThem();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(named[1], Is.EqualTo(OnlyJiraProd),
                $"WHAT: level 1 names [{string.Join(", ", named[1])}]. WHY: the only connection lists Story on level 1, so the admin must not be told it needs setting up. HOW: name every connection that lists at least one type on the level.");
            Assert.That(named[2], Is.Empty,
                $"WHAT: level 2 names [{string.Join(", ", named[2])}]. WHY: the connection stored an empty list there, so no unit on that level finds an item and the admin must be told to set it up. HOW: count a level as mapped only when its list holds a type.");
        }

        /// <summary>
        /// A level lists exactly the connections whose tracker fills it and whose connector uses no item types or
        /// whose mapping lists at least one type on it; a connection with no stored rows counts by its create defaults.
        /// Each world holds up to five connections over four levels with up to three types a list; the seed is printed
        /// on failure and replays the world.
        /// </summary>
        [Test]
        public async Task A_level_names_exactly_the_connections_that_map_it_in_every_generated_world()
        {
            for (var index = 0; index < Worlds; index++)
            {
                var world = index == 0 ? World.WithEveryCase() : World.Generate(new Random(FirstSeed + index), FirstSeed + index);
                await GivenAnInstanceHoldingFourLevels();
                foreach (var connection in world.Connections)
                {
                    await GivenAConnection(connection.Name, connection.Tracker, connection.Stored);
                }

                var named = await WhenTheLevelsAreAskedWhichConnectionsMapThem();
                var expected = await ThenTheRuleSaysThese(world);

                Assert.That(Describe(named), Is.EqualTo(Describe(expected)),
                    $"WHAT: the levels name [{Describe(named)}] where the rule names [{Describe(expected)}]. WHY: a level is mapped by the connections whose tracker fills it and that read no types or list one there, and a stored empty list maps nothing. "
                    + $"HOW: apply that rule per connection and level. Replay with seed {world.Seed} ({world.Describe()}).");
            }
        }

        private async Task GivenAnInstanceHoldingFourLevels()
        {
            harness?.Dispose();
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

        /// <summary>A new connection that stores the lists written as "place:type,type;place:type", or nothing when none are given.</summary>
        private async Task GivenAConnection(string name, WorkTrackingSystems tracker, string stored = "")
        {
            int id;
            using (var scope = harness.NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(tracker);
                connection.Name = name;
                dbContext.WorkTrackingSystemConnections.Add(connection);
                await dbContext.SaveChangesAsync();
                id = connection.Id;
            }

            if (stored.Length == 0)
            {
                return;
            }

            var levels = await HeldLevels();
            var lists = stored.Split(';').Select(part =>
            {
                var halves = part.Split(':');
                var level = levels.Single(held => held.Position.Place == int.Parse(halves[0], System.Globalization.CultureInfo.InvariantCulture)).Level;
                return new LevelTypes(level, halves[1].Length == 0 ? [] : halves[1].Split(','));
            }).ToList();
            using var writing = harness.NewScope();
            var outcome = await writing.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().SetStartingTypes(id, lists);
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(), $"Setting up the scenario: storing [{stored}] for {name} answered {outcome}.");
        }

        private async Task<IReadOnlyDictionary<int, string[]>> WhenTheLevelsAreAskedWhichConnectionsMapThem()
        {
            var places = (await HeldLevels()).ToDictionary(level => level.Level, level => level.Position.Place);
            var method = typeof(IOrganisationStructureQuery).GetMethod("ConnectionsMappingEachLevel");
            Assert.That(method, Is.Not.Null,
                "WHAT: the read side offers no ConnectionsMappingEachLevel. WHY: the Levels table marks a level as not set up yet only when it knows which connections map it. HOW: add it to the structure query, answering for each held level the names of the connections that map it.");
            using var scope = harness!.NewScope();
            var arguments = method!.GetParameters().Select(parameter => parameter.ParameterType == typeof(CancellationToken) ? (object)CancellationToken.None : throw new InvalidOperationException($"Unexpected parameter {parameter.Name}")).ToArray();
            var answer = await Await(method.Invoke(scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>(), arguments));
            Assert.That(answer, Is.InstanceOf<System.Collections.IEnumerable>(),
                $"WHAT: the answer was {answer ?? "nothing"}. WHY: the table needs one entry for each held level. HOW: answer a list with the level and the names of the connections that map it.");

            var named = new Dictionary<int, string[]>();
            foreach (var row in ((System.Collections.IEnumerable)answer!).Cast<object>())
            {
                var properties = row.GetType().GetProperties();
                var level = properties.SingleOrDefault(property => property.PropertyType == typeof(LevelId));
                var names = properties.SingleOrDefault(property => property.PropertyType != typeof(string) && typeof(IEnumerable<string>).IsAssignableFrom(property.PropertyType));
                Assert.That(level is not null && names is not null, Is.True,
                    $"WHAT: an entry of the answer carries no level or no list of connection names ({row.GetType().Name}). WHY: the table reads both. HOW: give each entry its level and its connection names.");
                named[places[(LevelId)level!.GetValue(row)!]] = [.. ((IEnumerable<string>)names!.GetValue(row)!).Order(StringComparer.Ordinal)];
            }

            Assert.That(named.Keys.Order(), Is.EqualTo(places.Values.Order()),
                $"WHAT: the answer covers places [{string.Join(", ", named.Keys.Order())}] of the held places [{string.Join(", ", places.Values.Order())}]. WHY: an absent level would read as unknown, not as not set up. HOW: answer every held level, with an empty list where no connection maps it.");
            return named;
        }

        /// <summary>The rule written from the statement: the connection's own reach and what Connection mapping shows for it.</summary>
        private async Task<IReadOnlyDictionary<int, string[]>> ThenTheRuleSaysThese(World world)
        {
            var levels = await HeldLevels();
            var expected = levels.ToDictionary(level => level.Position.Place, _ => new List<string>());
            using var scope = harness!.NewScope();
            var administration = scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>();
            using var reading = harness.NewScope();
            var connections = reading.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.ToList();
            foreach (var generated in world.Connections)
            {
                var shown = await administration.Read(connections.Single(connection => connection.Name == generated.Name).Id);
                var lists = ((MappingRead.Found)shown).Mapping.Levels.ToDictionary(level => levels.Single(held => held.Level == level.Level).Position.Place, level => level.Types.Count);
                foreach (var place in expected.Keys.Where(place => generated.Fills(place)))
                {
                    if (!generated.ReadsTypes || lists.GetValueOrDefault(place) > 0)
                    {
                        expected[place].Add(generated.Name);
                    }
                }
            }

            return expected.ToDictionary(pair => pair.Key, pair => pair.Value.Order(StringComparer.Ordinal).ToArray());
        }

        private async Task<IReadOnlyList<LevelView>> HeldLevels()
        {
            using var scope = harness!.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            Assert.That(read, Is.InstanceOf<StructureRead.Migrated>(), $"Setting up the scenario: the levels are built at the first start, but the structure read {read}.");
            return [.. ((StructureRead.Migrated)read).Structure.Levels.OrderBy(level => level.Position)];
        }

        private static string Describe(IReadOnlyDictionary<int, string[]> named)
            => string.Join("|", named.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{string.Join(",", pair.Value)}"));

        private static async Task<object?> Await(object? result)
        {
            if (result is not Task task)
            {
                return result;
            }

            await task;
            return task.GetType().IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
        }

        private sealed record GeneratedConnection(string Name, WorkTrackingSystems Tracker, string Stored)
        {
            public bool ReadsTypes => Tracker != WorkTrackingSystems.Linear;

            /// <summary>The places a tracker's items can fill: ServiceNow the leaf only, Linear the leaf and the place above it, the others every place.</summary>
            public bool Fills(int place) => Tracker switch
            {
                WorkTrackingSystems.ServiceNow => place == 1,
                WorkTrackingSystems.Linear => place <= 2,
                _ => true,
            };
        }

        private sealed record World(int Seed, IReadOnlyList<GeneratedConnection> Connections)
        {
            public string Describe() => string.Join("; ", Connections.Select(connection => $"{connection.Name} {connection.Tracker} [{connection.Stored}]"));

            /// <summary>A Linear connection, a ServiceNow connection, a connection whose lists are all empty and a connection with nothing stored.</summary>
            public static World WithEveryCase() => new(FirstSeed,
            [
                new("Linear board", WorkTrackingSystems.Linear, ""),
                new("ServiceNow incidents", WorkTrackingSystems.ServiceNow, "1:Incident"),
                new("Jira empty", WorkTrackingSystems.Jira, "1:;2:;3:;4:"),
                new("Azure DevOps fresh", WorkTrackingSystems.AzureDevOps, ""),
            ]);

            public static World Generate(Random random, int seed)
            {
                var trackers = new[] { WorkTrackingSystems.Jira, WorkTrackingSystems.AzureDevOps, WorkTrackingSystems.ServiceNow, WorkTrackingSystems.Linear, WorkTrackingSystems.Csv };
                var connections = Enumerable.Range(0, random.Next(1, 6)).Select(index =>
                {
                    var tracker = trackers[random.Next(trackers.Length)];
                    var stored = tracker == WorkTrackingSystems.Linear || random.Next(2) == 0 ? "" : StoredLists(random, tracker == WorkTrackingSystems.ServiceNow ? 1 : random.Next(1, 5));
                    return new GeneratedConnection($"Connection {index}", tracker, stored);
                }).ToList();
                return new World(seed, connections);
            }

            private static string StoredLists(Random random, int levels)
                => string.Join(";", Enumerable.Range(1, levels).Select(place => $"{place}:{string.Join(",", TypePool.OrderBy(_ => random.Next()).Take(random.Next(0, 4)))}"));
        }
    }
}
