using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A connection added after the upgrade has no stored item-type list until its first write. A Team save that
    /// moves the Team onto it adds that list with its own commit; when a System Admin's edit of the same connection
    /// writes the first list while the save is under way, the save loses that race and is refused like any other
    /// save that a mapping edit overtook, never failing as an error.
    ///
    /// The installation is an upgraded one: a Jira connection holding Team A (Story, Bug), and a second Jira
    /// connection added afterwards that holds no unit and has no stored list.
    /// </summary>
    [TestFixture]
    public class ConnectionMappingFirstWriteRaceTest
    {
        private const string FirstJira = "letpeoplework.atlassian.net";

        private const string AddedJira = "letpeoplework-two.atlassian.net";

        private const string TeamA = "Team A";

        private static readonly string[] StoryBug = ["Story", "Bug"];

        private ServicePortHarness harness = null!;

        private AnotherWriteInBetween another = null!;

        [SetUp]
        public void SetUp()
        {
            another = new AnotherWriteInBetween();
            var queue = new QueueThatRunsAtOnce();
            var inBetween = another;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped<UnitItemTypes>();
                services.AddScoped<IUnitItemTypes>(provider => new UnitItemTypesThatAnotherWriteOvertakes(
                    provider.GetRequiredService<UnitItemTypes>(), provider.GetRequiredService<IServiceScopeFactory>(), inBetween));
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_Team_save_that_loses_the_first_write_of_its_new_connections_list_is_refused_as_changed_meanwhile()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenAConnectionWasAddedAfterTheUpgrade();
            var version = await GivenTheAdminReadTheVersion(AddedJira);
            var addition = GivenAnAdditionCommitsWhileTheNextSaveIsUnderWay(AddedJira, LevelId.Team, "Spike", version);

            var outcome = await WhenTeamAIsMovedTo(AddedJira, "User Story", "Bug");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(addition.Outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: the addition that overtook the save answered {addition.Outcome?.ToString() ?? "nothing"}. WHY: it was decided on the version the admin read, with no list stored yet. "
                + "HOW: write the first list of a connection when no row was there at the version read.");
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.ChangedMeanwhile>(),
                $"WHAT: the save moving {TeamA} onto {AddedJira}, whose first list an admin wrote while the save was under way, answered {outcome}. "
                + "WHY: the save's own first list is refused by the stored one, the same lost race a changed list answers as changed meanwhile, and an error would reach the person as a server failure. "
                + "HOW: answer the database's refusal of the save's first list, once another write stored that connection's list, as changed meanwhile.");
            ThenTeamAStaysOn(FirstJira);
        }

        private async Task GivenTheUpgradedInstallationHasStarted()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = AConnection(FirstJira);
                dbContext.WorkTrackingSystemConnections.Add(jira);
                await dbContext.SaveChangesAsync();

                dbContext.Teams.Add(ATeam(TeamA, jira.Id, StoryBug));
                await dbContext.SaveChangesAsync();
            }

            using (var scope = harness.NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }
        }

        private async Task GivenAConnectionWasAddedAfterTheUpgrade()
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.WorkTrackingSystemConnections.Add(AConnection(AddedJira));
            await dbContext.SaveChangesAsync();
        }

        private async Task<string> GivenTheAdminReadTheVersion(string connection)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(id);
            Assert.That(read, Is.InstanceOf<MappingRead.Found>(), $"Setting up the scenario: reading the mapping of {connection} answered {read}.");
            return ((MappingRead.Found)read).Mapping.Version;
        }

        private WriteInBetween<MappingWriteOutcome> GivenAnAdditionCommitsWhileTheNextSaveIsUnderWay(string connection, LevelId level, string type, string version)
        {
            var id = ConnectionNamed(connection);
            return another.WillWrite(provider => provider.GetRequiredService<IConnectionMappingAdministration>().Add(id, level, type, version));
        }

        private async Task<UnitSaveOutcome> WhenTeamAIsMovedTo(string connection, params string[] types)
        {
            var teamId = TeamNamed(TeamA);
            var connectionId = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(teamId, saved =>
            {
                saved.WorkTrackingSystemConnectionId = connectionId;
                saved.WorkItemTypes = [.. types];
            }, CancellationToken.None);
        }

        private void ThenTeamAStaysOn(string connection)
        {
            var expected = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(candidate => candidate.Name == TeamA);
            Assert.That(team.WorkTrackingSystemConnectionId, Is.EqualTo(expected),
                $"WHAT: {TeamA} reads connection {team.WorkTrackingSystemConnectionId} after a refused save. WHY: a refused save keeps nothing of the request. HOW: roll the whole save back when its first list loses.");
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private int TeamNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(team => team.Name == name).Id;
        }

        private static WorkTrackingSystemConnection AConnection(string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = name;
            return connection;
        }

        private static Team ATeam(string name, int connectionId, string[] types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
            WorkItemTypes = [.. types],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };
    }
}
