using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A unit takes only a connection whose tracker can fill the unit's level: ServiceNow fills the Team level, Linear
    /// the Team level and the level right above it, Jira, Azure DevOps and CSV every level. Creating a unit on a level
    /// its connection cannot fill, and changing a unit to such a connection, is refused and saves nothing.
    /// Every scenario runs on a Premium instance with three levels and one connection per tracker.
    /// </summary>
    [TestFixture]
    public class UnitsTakeOnlyConnectionsThatFillTheirLevelTest
    {
        private const string LevelNotFilledByConnection = "LevelNotFilledByConnection";

        private const string Saved = nameof(UnitSaveOutcome.UnitSaved);

        private const string Jira = "letpeoplework.atlassian.net";

        private const string SecondJira = "letpeoplework-2.atlassian.net";

        private static readonly (WorkTrackingSystems Tracker, string Name, int? Highest)[] Trackers =
        [
            (WorkTrackingSystems.ServiceNow, "ServiceNow", 1),
            (WorkTrackingSystems.Linear, "Linear", 2),
            (WorkTrackingSystems.Jira, "Jira", null),
            (WorkTrackingSystems.AzureDevOps, "Azure_DevOps", null),
            (WorkTrackingSystems.Csv, "CSV", null),
        ];

        private static readonly string[] TheCheckoutUnit = ["Checkout"];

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

        /// <summary>L5: a create is refused exactly when the connection's reach does not fill the unit's level, for every tracker on every upper level.</summary>
        [TestCaseSource(nameof(EveryTrackerOnEveryUpperLevel))]
        public async Task Creating_an_upper_unit_is_refused_exactly_when_its_connection_cannot_fill_its_level(WorkTrackingSystems tracker, int place, bool fills)
        {
            await GivenAnInstanceWithThreeLevelsAndAConnectionOf(tracker);

            var answer = await WhenAnUpperUnitIsCreatedOn(place, ConnectionOf(tracker));

            using var _ = Assert.EnterMultipleScope();
            ThenTheAnswerIs(answer, fills ? Saved : LevelNotFilledByConnection, $"creating an upper unit on place {place} with a {tracker} connection");
            var names = await UpperUnitNames();
            Assert.That(names, Is.EqualTo(fills ? TheCheckoutUnit : []),
                $"WHAT: after creating an upper unit on place {place} with a {tracker} connection the instance holds [{string.Join(", ", names)}]. "
                + "WHY: a refused create saves nothing and an accepted one saves the unit. HOW: refuse before the unit is stored.");
        }

        /// <summary>L5: the leaf level is filled by every tracker.</summary>
        [TestCaseSource(nameof(EveryTracker))]
        public async Task Creating_a_leaf_unit_is_accepted_whatever_the_tracker(WorkTrackingSystems tracker)
        {
            await GivenAnInstanceWithThreeLevelsAndAConnectionOf(tracker);

            var answer = await WhenALeafUnitIsCreatedWith(ConnectionOf(tracker));

            ThenTheAnswerIs(answer, Saved, $"creating a leaf unit with a {tracker} connection");
        }

        /// <summary>L5: a connection change is refused exactly when the new connection cannot fill the unit's level, and the unit keeps its connection.</summary>
        [TestCase(WorkTrackingSystems.ServiceNow, false, TestName = "Changing_an_upper_unit_to_a_ServiceNow_connection_is_refused_and_keeps_its_connection")]
        [TestCase(WorkTrackingSystems.Linear, false, TestName = "Changing_an_upper_unit_to_a_Linear_connection_is_refused_and_keeps_its_connection")]
        [TestCase(WorkTrackingSystems.Jira, true, TestName = "Changing_an_upper_unit_to_another_Jira_connection_is_saved")]
        public async Task Changing_the_connection_of_an_upper_unit_is_refused_exactly_when_the_new_one_cannot_fill_its_level(WorkTrackingSystems target, bool fills)
        {
            await GivenAnInstanceWithThreeLevelsAndAConnectionOf(target);
            await GivenAnUpperUnitOnPlace(3, Jira);

            var answer = await WhenTheUpperUnitIsChangedTo(target == WorkTrackingSystems.Jira ? SecondJira : ConnectionOf(target));

            using var _ = Assert.EnterMultipleScope();
            ThenTheAnswerIs(answer, fills ? Saved : LevelNotFilledByConnection, $"changing a place-3 Jira unit to a {target} connection");
            var expected = fills ? SecondJira : Jira;
            var actual = await ConnectionNameOfTheUpperUnit();
            Assert.That(actual, Is.EqualTo(expected),
                $"WHAT: after changing a place-3 Jira unit to a {target} connection the unit is on {actual}, expected {expected}. "
                + "WHY: a refused change saves nothing and an accepted one moves the unit. HOW: refuse before the change is stored.");
        }

        private static IEnumerable<TestCaseData> EveryTrackerOnEveryUpperLevel()
        {
            foreach (var (tracker, name, highest) in Trackers)
            {
                foreach (var place in new[] { 2, 3 })
                {
                    var fills = highest is null || place <= highest;
                    yield return new TestCaseData(tracker, place, fills)
                        .SetName($"{(fills ? "Accepted" : "Refused")}_when_creating_an_upper_unit_on_place_{place}_with_a_{name}_connection");
                }
            }
        }

        private static IEnumerable<TestCaseData> EveryTracker()
            => Trackers.Select(entry => new TestCaseData(entry.Tracker).SetName($"Accepted_when_creating_a_leaf_unit_with_a_{entry.Name}_connection"));

        private static string ConnectionOf(WorkTrackingSystems tracker) => $"connection of {tracker}";

        private async Task GivenAnInstanceWithThreeLevelsAndAConnectionOf(WorkTrackingSystems tracker)
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                dbContext.WorkTrackingSystemConnections.Add(AConnection(tracker, ConnectionOf(tracker)));
                dbContext.WorkTrackingSystemConnections.Add(AConnection(WorkTrackingSystems.Jira, Jira));
                dbContext.WorkTrackingSystemConnections.Add(AConnection(WorkTrackingSystems.Jira, SecondJira));
                await dbContext.SaveChangesAsync();
            }

            using (var scope = harness.NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            for (var place = (await HeldLevels()).Count + 1; place <= 3; place++)
            {
                using var scope = harness.NewScope();
                var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                    .AddLevelOnTop(new LevelNames($"Layer {place}", $"Layers {place}", $"Goal {place}", $"Goals {place}"));
                Assert.That(added.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)), $"Setting up the scenario: adding the level on place {place} answered {added}.");
            }
        }

        private async Task GivenAnUpperUnitOnPlace(int place, string connection)
        {
            var answer = await WhenAnUpperUnitIsCreatedOn(place, connection);
            Assert.That(answer.GetType().Name, Is.EqualTo(Saved), $"Setting up the scenario: creating the upper unit on place {place} with {connection} answered {answer}.");
        }

        private async Task<UnitSaveOutcome> WhenAnUpperUnitIsCreatedOn(int place, string connection)
        {
            var level = (await HeldLevels()).Single(held => held.Position == LevelPosition.At(place)).Level;
            using var scope = harness.NewScope();
            var unit = new Portfolio
            {
                Name = "Checkout",
                WorkTrackingSystemConnectionId = ConnectionNamed(scope, connection),
                DataRetrievalValue = "project = CHECKOUT",
                WorkItemTypes = [],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(level, unit, CancellationToken.None);
        }

        private async Task<UnitSaveOutcome> WhenALeafUnitIsCreatedWith(string connection)
        {
            using var scope = harness.NewScope();
            var team = new Team
            {
                Name = "Payments",
                WorkTrackingSystemConnectionId = ConnectionNamed(scope, connection),
                DataRetrievalValue = "project = PAY",
                WorkItemTypes = [],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(team, CancellationToken.None);
        }

        private async Task<UnitSaveOutcome> WhenTheUpperUnitIsChangedTo(string connection)
        {
            using var scope = harness.NewScope();
            var id = ConnectionNamed(scope, connection);
            var unitId = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(each => each.Id).SingleAsync();
            return await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SavePortfolio(unitId, portfolio => portfolio.WorkTrackingSystemConnectionId = id, CancellationToken.None);
        }

        private static void ThenTheAnswerIs(UnitSaveOutcome answer, string expected, string what)
            => Assert.That(answer.GetType().Name, Is.EqualTo(expected),
                $"WHAT: {what} answered {answer}, expected {expected}. "
                + "WHY: a connection can only be used for a level its tracker fills, and the admin learns that from one refusal. "
                + "HOW: refuse a level the connection's tracker cannot fill with the level-not-filled refusal before anything is saved.");

        private async Task<string[]> UpperUnitNames()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(each => each.Name).ToArrayAsync();
        }

        private async Task<string> ConnectionNameOfTheUpperUnit()
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connectionId = await dbContext.Portfolios.Select(each => each.WorkTrackingSystemConnectionId).SingleAsync();
            return await dbContext.WorkTrackingSystemConnections.Where(each => each.Id == connectionId).Select(each => each.Name).SingleAsync();
        }

        private async Task<IReadOnlyList<LevelView>> HeldLevels()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            Assert.That(read, Is.InstanceOf<StructureRead.Migrated>(), $"Setting up the scenario: the levels are built at the first start, but the structure read {read}.");
            return [.. ((StructureRead.Migrated)read).Structure.Levels.OrderBy(level => level.Position)];
        }

        private static int ConnectionNamed(IServiceScope scope, string name)
            => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems system, string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(system);
            connection.Name = name;
            return connection;
        }
    }
}
