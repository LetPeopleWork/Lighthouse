using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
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
    /// Each connection offers only the levels its tracker can fill: a ServiceNow connection the Team level, a Linear
    /// connection the Team level and the level right above it, a Jira, Azure DevOps or CSV connection every level.
    /// Connection mapping lists only those levels, refuses a write on any other, copies only those and stores the
    /// defaults of a new connection only on them. Rows already stored on a level the connection cannot fill are deleted
    /// silently when the instance starts and after a level is added or removed; adding the level itself is never refused.
    ///
    /// Every scenario runs on a Premium instance whose levels were built at its first start. A row a scenario writes
    /// "directly" stands for one an older release or a hand edit of the database left behind.
    /// </summary>
    [TestFixture]
    public class ConnectionsFillOnlyTheirLevelsTest
    {
        private const string ServiceNow = "letpeoplework.service-now.com";

        private const string Linear = "linear.app/letpeoplework";

        private const string Jira = "letpeoplework.atlassian.net";

        private const string SecondConnection = "the second connection";

        private const string LevelNotFilledByConnector = "LevelNotFilledByConnector";

        private static readonly int[] TheTeamLevelOnly = [1];

        private static readonly int[] TheFirstTwoLevels = [1, 2];

        private static readonly int[] TheFirstThreeLevels = [1, 2, 3];

        private static readonly int[] AllTenLevels = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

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

        /// <summary>L1: Every fills every place; UpTo(h) fills a place exactly when it is not above h. Place 10 stands for any depth.</summary>
        [TestCase(WorkTrackingSystems.ServiceNow, new[] { 1 }, TestName = "Connection_mapping_of_a_ServiceNow_connection_lists_the_Team_level_only")]
        [TestCase(WorkTrackingSystems.Linear, new[] { 1, 2 }, TestName = "Connection_mapping_of_a_Linear_connection_lists_the_first_two_levels_only")]
        [TestCase(WorkTrackingSystems.Jira, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, TestName = "Connection_mapping_of_a_Jira_connection_lists_every_level")]
        [TestCase(WorkTrackingSystems.AzureDevOps, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, TestName = "Connection_mapping_of_an_Azure_DevOps_connection_lists_every_level")]
        [TestCase(WorkTrackingSystems.Csv, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, TestName = "Connection_mapping_of_a_CSV_connection_lists_every_level")]
        public async Task Connection_mapping_lists_only_the_levels_the_connection_can_fill(WorkTrackingSystems tracker, int[] places)
        {
            await GivenTheInstanceStartedWith((tracker, Jira));
            await GivenTheInstanceHoldsLevelsUpToPlace(10);

            var listed = await WhenTheMappingIsRead(Jira);

            Assert.That(listed, Is.EqualTo(places),
                $"WHAT: Connection mapping of a {tracker} connection lists the levels on places [{string.Join(", ", listed)}] of ten, expected [{string.Join(", ", places)}]. "
                + "WHY: a tracker fills only the levels its items can reach, and a level it cannot fill must not be offered for mapping. "
                + "HOW: list only the held levels the connection's tracker fills, in place order.");
        }

        /// <summary>A write on a level the connection cannot fill is refused, and the refusals keep their order: connection, item types, level held, level filled.</summary>
        [TestCaseSource(nameof(RefusedWrites))]
        public async Task A_refused_mapping_write_stores_nothing(MappingWrite write)
        {
            await GivenTheInstanceStartedWith((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Linear, Linear), (WorkTrackingSystems.Jira, Jira));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            var before = await StoredRowsOf(write.Connection);

            var answer = await WhenTheAdminWrites(write);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAnswerIs(answer, write);
            Assert.That(await StoredRowsOf(write.Connection), Is.EqualTo(before),
                $"WHAT: {write.Name} changed the stored mapping of {write.Connection}. WHY: a refused write writes nothing. HOW: refuse before anything is staged.");
        }

        [TestCaseSource(nameof(AcceptedWrites))]
        public async Task A_mapping_write_on_a_level_the_connection_fills_is_done(MappingWrite write)
        {
            await GivenTheInstanceStartedWith((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Jira, Jira));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);

            var answer = await WhenTheAdminWrites(write);

            ThenTheAnswerIs(answer, write);
        }

        [TestCase(WorkTrackingSystems.ServiceNow, new[] { 1 }, TestName = "Copying_onto_a_ServiceNow_connection_carries_the_Team_level_only")]
        [TestCase(WorkTrackingSystems.Jira, new[] { 1, 2, 3 }, TestName = "Copying_onto_a_Jira_connection_carries_every_level")]
        public async Task Copying_a_mapping_carries_only_the_levels_the_target_fills(WorkTrackingSystems tracker, int[] places)
        {
            await GivenTheInstanceStartedWith((tracker, Jira), (tracker, SecondConnection));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            await GivenRowsWereWrittenDirectly(Jira, TheFirstThreeLevels);

            var answer = await WhenTheMappingIsCopied(from: Jira, onto: SecondConnection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.GetType().Name, Is.EqualTo(nameof(MappingWriteOutcome.Done)),
                $"WHAT: copying a {tracker} mapping answered {answer}. WHY: a copy within one kind of tracker is done for the levels the target fills. HOW: copy those levels and answer Done.");
            ThenTheStoredRowsAre(await StoredRowsOf(SecondConnection), places, $"the copy target, a {tracker} connection");
        }

        /// <summary>L4: create defaults store rows only on levels the connection's tracker fills. Linear takes no write, so its defaults are never stored.</summary>
        [TestCase(WorkTrackingSystems.ServiceNow, new[] { 1 }, TestName = "A_new_ServiceNow_connection_stores_its_defaults_on_the_Team_level_only")]
        [TestCase(WorkTrackingSystems.Jira, new[] { 1, 2 }, TestName = "A_new_Jira_connection_stores_its_defaults_on_the_Team_level_and_the_level_above")]
        [TestCase(WorkTrackingSystems.AzureDevOps, new[] { 1, 2 }, TestName = "A_new_Azure_DevOps_connection_stores_its_defaults_on_the_Team_level_and_the_level_above")]
        [TestCase(WorkTrackingSystems.Csv, new[] { 1, 2 }, TestName = "A_new_CSV_connection_stores_its_defaults_on_the_Team_level_and_the_level_above")]
        public async Task A_new_connection_stores_its_defaults_only_on_levels_it_fills(WorkTrackingSystems tracker, int[] places)
        {
            await GivenTheInstanceStartedWith();
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            await GivenAConnectionIsAdded(tracker, SecondConnection);

            var answer = await WhenTheAdminAddsATypeToTheTeamLevelOf(SecondConnection);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.GetType().Name, Is.EqualTo(nameof(MappingWriteOutcome.Done)),
                $"WHAT: the first type added to a new {tracker} connection answered {answer}. WHY: every connection fills the Team level. HOW: add it and answer Done.");
            ThenTheStoredRowsAre(await StoredRowsOf(SecondConnection), places, $"a new {tracker} connection after its first write");
        }

        /// <summary>L3, the upgrade: a ServiceNow connection with a Team keeps no row on the level above the Teams, where the upgrade puts its create defaults today.</summary>
        [Test]
        public async Task The_first_start_stores_a_ServiceNow_connection_on_the_Team_level_only()
        {
            await GivenTheConnections((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Jira, Jira));
            await GivenATeamReads(ServiceNow, "Incident");
            await GivenATeamReads(Jira, "Story");

            await WhenTheInstanceStarts();

            using var _ = Assert.EnterMultipleScope();
            ThenTheStoredRowsAre(await StoredRowsOf(ServiceNow), TheTeamLevelOnly, "the ServiceNow connection after the first start");
            ThenTheStoredRowsAre(await StoredRowsOf(Jira), TheFirstTwoLevels, "the Jira connection after the first start");
        }

        /// <summary>L3: once the sweep has run, no stored row sits on a held level its connection cannot fill; rows on levels it fills stay.</summary>
        [Test]
        public async Task A_start_deletes_the_rows_on_levels_a_connection_cannot_fill_and_keeps_the_others()
        {
            await GivenTheInstanceStartedWith((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Linear, Linear), (WorkTrackingSystems.Jira, Jira));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            await GivenRowsWereWrittenDirectly(ServiceNow, 1, 2);
            await GivenRowsWereWrittenDirectly(Linear, TheFirstThreeLevels);
            await GivenRowsWereWrittenDirectly(Jira, TheFirstThreeLevels);

            await WhenTheInstanceStarts();

            await ThenEachConnectionStoresRowsOnlyOnTheLevelsItFills();
        }

        /// <summary>L2: sweeping a swept mapping deletes nothing more.</summary>
        [Test]
        public async Task A_second_start_deletes_nothing_more()
        {
            await GivenTheInstanceStartedWith((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Linear, Linear), (WorkTrackingSystems.Jira, Jira));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            await GivenRowsWereWrittenDirectly(ServiceNow, 1, 2);
            await GivenRowsWereWrittenDirectly(Linear, TheFirstThreeLevels);
            await GivenRowsWereWrittenDirectly(Jira, TheFirstThreeLevels);
            await GivenTheInstanceStartedAgain();

            await WhenTheInstanceStarts();

            await ThenEachConnectionStoresRowsOnlyOnTheLevelsItFills();
        }

        /// <summary>L3, after a level add: a row left on a removed level that comes back above the reach of its connection is deleted, and the add is not refused although no connection fills the new level.</summary>
        [Test]
        public async Task Adding_a_level_no_connection_can_fill_is_done_and_deletes_the_rows_now_out_of_reach()
        {
            await GivenTheInstanceStartedWith((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Linear, Linear));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            await GivenRowsWereWrittenDirectly(Linear, TheFirstTwoLevels);
            var removed = await GivenTheTopLevelWasRemoved();
            await GivenARowWasWrittenDirectlyOnTheRemovedLevel(Linear, removed);

            var answer = await WhenALevelIsAddedOnTop();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)),
                $"WHAT: adding a level on top answered {answer}. WHY: a level is added even when no connection can fill it. HOW: never consult what the connections fill when a level is added.");
            Assert.That(await PlaceOf(removed), Is.EqualTo(3),
                "Setting up the scenario: the added level takes the highest id held plus one, so it is the removed level again, on place 3.");
            ThenTheStoredRowsAre(await StoredRowsOf(Linear), TheFirstTwoLevels, "the Linear connection after a level was added on place 3");
        }

        /// <summary>L3, after a level removal: a row on a level the connection cannot fill does not outlive the next level change.</summary>
        [Test]
        public async Task Removing_a_level_deletes_the_rows_on_levels_a_connection_cannot_fill()
        {
            await GivenTheInstanceStartedWith((WorkTrackingSystems.ServiceNow, ServiceNow), (WorkTrackingSystems.Jira, Jira));
            await GivenTheInstanceHoldsLevelsUpToPlace(3);
            await GivenRowsWereWrittenDirectly(ServiceNow, 1, 2);
            await GivenRowsWereWrittenDirectly(Jira, 1, 2);

            var answer = await WhenTheTopLevelIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)),
                $"WHAT: removing the empty top level answered {answer}. WHY: an empty level is removed whatever the connections fill. HOW: remove it and answer Done.");
            ThenTheStoredRowsAre(await StoredRowsOf(ServiceNow), TheTeamLevelOnly, "the ServiceNow connection after a level was removed");
            ThenTheStoredRowsAre(await StoredRowsOf(Jira), TheFirstTwoLevels, "the Jira connection after a level was removed");
        }

        private static IEnumerable<TestCaseData> RefusedWrites()
        {
            yield return Write("adding a type to the level right above the Teams of a ServiceNow connection", ServiceNow,
                (admin, id, levelAt, version) => admin.Add(id, levelAt(2), "Change", version), LevelNotFilledByConnector);
            yield return Write("adding a type to the third level of a ServiceNow connection", ServiceNow,
                (admin, id, levelAt, version) => admin.Add(id, levelAt(3), "Initiative", version), LevelNotFilledByConnector);
            yield return Write("removing a type from the level right above the Teams of a ServiceNow connection", ServiceNow,
                (admin, id, levelAt, version) => admin.Remove(id, levelAt(2), "Epic", version, []), LevelNotFilledByConnector);
            yield return Write("adding a type to a level the instance does not hold on a ServiceNow connection", ServiceNow,
                (admin, id, levelAt, version) => admin.Add(id, levelAt(99), "Epic", version), nameof(MappingWriteOutcome.LevelNotFound));
            yield return Write("adding a type to the third level of a Linear connection", Linear,
                (admin, id, levelAt, version) => admin.Add(id, levelAt(3), "Initiative", version), nameof(MappingWriteOutcome.ConnectorUsesNoItemTypes));
        }

        private static IEnumerable<TestCaseData> AcceptedWrites()
        {
            yield return Write("adding a type to the Team level of a ServiceNow connection", ServiceNow,
                (admin, id, levelAt, version) => admin.Add(id, levelAt(1), "Incident", version), nameof(MappingWriteOutcome.Done));
            yield return Write("adding a type to the third level of a Jira connection", Jira,
                (admin, id, levelAt, version) => admin.Add(id, levelAt(3), "Initiative", version), nameof(MappingWriteOutcome.Done));
        }

        private static TestCaseData Write(string name, string connection, Func<IConnectionMappingAdministration, int, Func<int, LevelId>, string, Task<MappingWriteOutcome>> write, string answer)
            => new TestCaseData(new MappingWrite(name, connection, write, answer)).SetName($"{(answer == nameof(MappingWriteOutcome.Done) ? "Done" : "Refused")}_when_{name.Replace(' ', '_')}");

        private async Task GivenTheConnections(params (WorkTrackingSystems Tracker, string Name)[] connections)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.WorkTrackingSystemConnections.AddRange(connections.Select(connection => AConnection(connection.Tracker, connection.Name)));
            await dbContext.SaveChangesAsync();
        }

        private async Task GivenTheInstanceStartedWith(params (WorkTrackingSystems Tracker, string Name)[] connections)
        {
            await GivenTheConnections(connections);
            await TheInstanceStarts();
        }

        private async Task GivenATeamReads(string connection, string type)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Teams.Add(new Team
            {
                Name = $"Team on {connection}",
                WorkTrackingSystemConnectionId = id,
                DataRetrievalValue = "project = TEAM",
                WorkItemTypes = [type],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            });
            await dbContext.SaveChangesAsync();
        }

        private Task GivenTheInstanceStartedAgain() => TheInstanceStarts();

        private async Task GivenAConnectionIsAdded(WorkTrackingSystems tracker, string name)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.WorkTrackingSystemConnections.Add(AConnection(tracker, name));
            await dbContext.SaveChangesAsync();
        }

        private async Task GivenTheInstanceHoldsLevelsUpToPlace(int top)
        {
            for (var place = (await HeldLevels()).Count + 1; place <= top; place++)
            {
                var answer = await ALevelIsAddedOnTop(place);
                Assert.That(answer.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)), $"Setting up the scenario: adding the level on place {place} answered {answer}.");
            }
        }

        private async Task<LevelId> GivenTheTopLevelWasRemoved()
        {
            var top = (await HeldLevels())[^1].Level;
            var answer = await WhenTheTopLevelIsRemoved();
            Assert.That(answer.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)), $"Setting up the scenario: removing the top level answered {answer}.");
            return top;
        }

        private async Task GivenRowsWereWrittenDirectly(string connection, params int[] places)
        {
            var levels = await HeldLevels();
            await WriteRowsDirectly(connection, [.. places.Select(place => levels.Single(level => level.Position == LevelPosition.At(place)).Level)]);
            var stored = await StoredRowsOf(connection);
            Assert.That(stored, Is.SupersetOf(places), $"Setting up the scenario: the rows written on places [{string.Join(", ", places)}] of {connection} read back as [{string.Join(", ", stored)}].");
        }

        private async Task GivenARowWasWrittenDirectlyOnTheRemovedLevel(string connection, LevelId removed)
        {
            await WriteRowsDirectly(connection, [removed]);
            var keys = await StoredLevelKeysOf(connection);
            Assert.That(keys, Does.Contain(removed.ToString()), $"Setting up the scenario: the row written on the removed level {removed} of {connection} was not stored; it holds [{string.Join(", ", keys)}].");
        }

        private async Task<int[]> WhenTheMappingIsRead(string connection)
        {
            var id = ConnectionNamed(connection);
            MappingRead read;
            using (var scope = harness.NewScope())
            {
                read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(id);
            }

            Assert.That(read, Is.InstanceOf<MappingRead.Found>(), $"WHAT: reading the mapping of {connection} answered {read}. WHY: the tab shows every connection's mapping. HOW: answer the mapping.");
            var levels = await HeldLevels();
            return [.. ((MappingRead.Found)read).Mapping.Levels.Select(listed => levels.Single(level => level.Level == listed.Level).Position.Place)];
        }

        private async Task<MappingWriteOutcome> WhenTheAdminWrites(MappingWrite write)
        {
            var id = ConnectionNamed(write.Connection);
            var version = await VersionOf(id);
            var levels = await HeldLevels();
            var noSuchLevel = LevelId.FromNumber(levels.Max(level => level.Level.ToNumber()) + 100);
            LevelId LevelAt(int place) => levels.SingleOrDefault(level => level.Position == LevelPosition.At(place))?.Level ?? noSuchLevel;
            using var scope = harness.NewScope();
            return await write.Write(scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>(), id, LevelAt, version);
        }

        private async Task<MappingWriteOutcome> WhenTheMappingIsCopied(string from, string onto)
        {
            var source = ConnectionNamed(from);
            var target = ConnectionNamed(onto);
            var targetVersion = await VersionOf(target);
            var sourceVersion = await VersionOf(source);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Copy(target, source, targetVersion, sourceVersion, []);
        }

        private async Task<MappingWriteOutcome> WhenTheAdminAddsATypeToTheTeamLevelOf(string connection)
        {
            var id = ConnectionNamed(connection);
            var version = await VersionOf(id);
            var leaf = (await HeldLevels())[0].Level;
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Add(id, leaf, "Chore", version);
        }

        private Task WhenTheInstanceStarts() => TheInstanceStarts();

        private Task<LevelWriteOutcome> WhenALevelIsAddedOnTop() => ALevelIsAddedOnTop(3);

        private async Task<LevelWriteOutcome> WhenTheTopLevelIsRemoved()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
        }

        private static void ThenTheAnswerIs(MappingWriteOutcome answer, MappingWrite write)
            => Assert.That(answer.GetType().Name, Is.EqualTo(write.Answer),
                $"WHAT: {write.Name} answered {answer}, expected {write.Answer}. WHY: a connection takes types only on the levels its tracker fills, and the admin learns which check refused the write "
                + "in the order: connection, item types, level held, level filled. HOW: refuse a level the tracker cannot fill with LevelNotFilledByConnector after the earlier checks.");

        private async Task ThenEachConnectionStoresRowsOnlyOnTheLevelsItFills()
        {
            using var _ = Assert.EnterMultipleScope();
            ThenTheStoredRowsAre(await StoredRowsOf(ServiceNow), TheTeamLevelOnly, "the ServiceNow connection");
            ThenTheStoredRowsAre(await StoredRowsOf(Linear), TheFirstTwoLevels, "the Linear connection");
            ThenTheStoredRowsAre(await StoredRowsOf(Jira), TheFirstThreeLevels, "the Jira connection");
        }

        private static void ThenTheStoredRowsAre(int[] stored, int[] places, string whose)
            => Assert.That(stored, Is.EqualTo(places),
                $"WHAT: {whose} stores mapping rows on places [{string.Join(", ", stored)}], expected [{string.Join(", ", places)}]. "
                + "WHY: a row on a level the tracker cannot fill would offer types nobody can read, and rows on levels it fills are the admin's work. "
                + "HOW: store and keep rows only on the levels the tracker fills, and delete the others at start-up and after every level add or removal.");

        private async Task TheInstanceStarts()
        {
            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task<LevelWriteOutcome> ALevelIsAddedOnTop(int place)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                .AddLevelOnTop(new LevelNames($"Layer {place}", $"Layers {place}", $"Goal {place}", $"Goals {place}"));
        }

        private async Task WriteRowsDirectly(string connection, IReadOnlyList<LevelId> levels)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var store = scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>();
            var stored = (await store.All(CancellationToken.None)).SingleOrDefault(mapping => mapping.ConnectionId == id);
            var types = new Dictionary<LevelId, IReadOnlyList<string>>();
            foreach (var level in stored?.MappedLevels ?? [])
            {
                types[level] = stored!.TypesOn(level);
            }

            foreach (var level in levels)
            {
                types[level] = [$"Item of {level}"];
            }

            await store.Save(ConnectionMapping.From(id, types), CancellationToken.None);
        }

        private async Task<int[]> StoredRowsOf(string connection)
        {
            var keys = await StoredLevelKeysOf(connection);
            var levels = await HeldLevels();
            return [.. levels.Where(level => keys.Contains(level.Level.ToString())).Select(level => level.Position.Place).Order()];
        }

        private async Task<IReadOnlyList<string>> StoredLevelKeysOf(string connection)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var mappings = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None);
            return [.. mappings.Where(mapping => mapping.ConnectionId == id).SelectMany(mapping => mapping.TypesByLevel.Keys)];
        }

        private async Task<int> PlaceOf(LevelId level) => (await HeldLevels()).Single(held => held.Level == level).Position.Place;

        private async Task<IReadOnlyList<LevelView>> HeldLevels()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            Assert.That(read, Is.InstanceOf<StructureRead.Migrated>(), $"Setting up the scenario: the levels are built at the first start, but the structure read {read}.");
            return [.. ((StructureRead.Migrated)read).Structure.Levels.OrderBy(level => level.Position)];
        }

        private async Task<string> VersionOf(int connectionId)
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(connectionId);
            return ((MappingRead.Found)read).Mapping.Version;
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems system, string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(system);
            connection.Name = name;
            return connection;
        }

        public sealed record MappingWrite(string Name, string Connection, Func<IConnectionMappingAdministration, int, Func<int, LevelId>, string, Task<MappingWriteOutcome>> Write, string Answer)
        {
            public override string ToString() => Name;
        }
    }
}
