using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.API.Integration
{
    [TestFixture]
    public class TeamThroughputHistoryValidationIntegrationTest : IntegrationFixture
    {
        private const string ThroughputHistoryError = "Throughput history must be at least 1 day.";
        private const int StoredThroughputHistory = 45;
        private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);

        private TestWebApplicationFactory<Program> rootFactory = null!;
        private WebApplicationFactory<Program> factory = null!;
        private HttpClient client = null!;
        private Mock<ILicenseService> licenseServiceMock = null!;
        private int seededTeamId;
        private int seededConnectionId;

        private DateTime InstanceToday => factory.Services.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;

        // The memo keeps notes per owner id for as long as the host lives, and every test's fresh
        // database numbers its owners from one again, so each test hands back the owners it seeded.
        private readonly List<(int OwnerId, OwnerType OwnerType)> ownersSeeded = [];

        [OneTimeSetUp]
        public void StartTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeSetUp);

            rootFactory = new TestWebApplicationFactory<Program>();

            licenseServiceMock = new Mock<ILicenseService>();

            factory = TestWebApplicationFactory<Program>.WithTestAuthentication(rootFactory)
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<ILicenseService>();
                        services.AddScoped(_ => licenseServiceMock.Object);
                    });
                });
        }

        [SetUp]
        public void Init()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            ownersSeeded.Clear();
            licenseServiceMock.Reset();
            licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);

            rootFactory.Clock.Reset();
            rootFactory.UseFreshDatabase();
            factory.ForgetTheCachedMetrics();

            client = factory.CreateClient();

            using var setupScope = factory.Services.CreateScope();
            var dbContext = setupScope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Data.LighthouseAppContext>();
            dbContext.Database.EnsureDeleted();
            dbContext.Database.EnsureCreated();

            SeedTeam();
        }

        [TearDown]
        public async Task LeaveTheHostIdle()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            try
            {
                await SharedHostTearDown.LeaveTheHostIdleOrFail(factory.Services);
            }
            finally
            {
                await SharedHostCleanup.ForgetOwners(factory.Services, ownersSeeded);

                using (var scope = factory.Services.CreateScope())
                {
                    await scope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Data.LighthouseAppContext>().Database.EnsureDeletedAsync();
                }

                client.Dispose();
            }
        }

        [OneTimeTearDown]
        public void StopTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeTearDown);

            factory?.Dispose();
            rootFactory?.Dispose();
        }

        [TestCase(0)]
        [TestCase(-5)]
        public async Task PostTeam_ThroughputHistoryNotPositiveWithoutFixedDates_Returns400AndCreatesNoTeam(int throughputHistory)
        {
            var teamSetting = BuildTeamSettingDto();
            teamSetting.ThroughputHistory = throughputHistory;

            client.AsSystemAdmin();
            var response = await client.PostAsJsonAsync("/api/latest/teams", teamSetting);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain(ThroughputHistoryError));
                Assert.That(CountTeams(), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task PutTeam_ThroughputHistoryZeroWithoutFixedDates_Returns400AndKeepsStoredValue()
        {
            var teamSetting = BuildTeamSettingDto();
            teamSetting.Id = seededTeamId;
            teamSetting.ThroughputHistory = 0;

            client.AsTeamAdmin(seededTeamId);
            var response = await client.PutAsJsonAsync($"/api/latest/teams/{seededTeamId}", teamSetting);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain(ThroughputHistoryError));
                Assert.That(StoredCapacity(seededTeamId).ThroughputHistoryDays, Is.EqualTo(StoredThroughputHistory));
            }
        }

        [Test]
        public async Task PutTeam_StoredThroughputHistoryZero_SavesAnotherSettingAndKeepsZero()
        {
            StoreThroughputHistoryDirectly(seededTeamId, 0);

            var teamSetting = BuildTeamSettingDto();
            teamSetting.Id = seededTeamId;
            teamSetting.ThroughputHistory = 0;
            teamSetting.SystemWIPLimit = 7;

            client.AsTeamAdmin(seededTeamId);
            var response = await client.PutAsJsonAsync($"/api/latest/teams/{seededTeamId}", teamSetting);

            var body = await response.Content.ReadAsStringAsync();
            var storedTeam = LoadTeamFromDatabase(seededTeamId);
            var storedCapacity = StoredCapacity(seededTeamId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);
                Assert.That(storedTeam.SystemWIPLimit, Is.EqualTo(7));
                Assert.That(storedCapacity.ThroughputHistoryDays, Is.Zero);
            }
        }

        [Test]
        public async Task PutTeam_StoredThroughputHistoryZero_NegativeWithoutFixedDates_Returns400AndKeepsZero()
        {
            StoreThroughputHistoryDirectly(seededTeamId, 0);

            var teamSetting = BuildTeamSettingDto();
            teamSetting.Id = seededTeamId;
            teamSetting.ThroughputHistory = -3;

            client.AsTeamAdmin(seededTeamId);
            var response = await client.PutAsJsonAsync($"/api/latest/teams/{seededTeamId}", teamSetting);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain(ThroughputHistoryError));
                Assert.That(StoredCapacity(seededTeamId).ThroughputHistoryDays, Is.Zero);
            }
        }

        [Test]
        public async Task PutTeam_ThroughputHistoryZeroWithFixedDates_IsAccepted()
        {
            var teamSetting = BuildTeamSettingDto();
            teamSetting.Id = seededTeamId;
            teamSetting.ThroughputHistory = 0;
            teamSetting.UseFixedDatesForThroughput = true;
            teamSetting.ThroughputHistoryStartDate = InstanceToday.AddDays(-60);
            teamSetting.ThroughputHistoryEndDate = InstanceToday.AddDays(-1);

            client.AsTeamAdmin(seededTeamId);
            var response = await client.PutAsJsonAsync($"/api/latest/teams/{seededTeamId}", teamSetting);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);
                Assert.That(StoredCapacity(seededTeamId).UseFixedDatesForThroughput, Is.True);
            }
        }

        [Test]
        public async Task PostTeam_ThroughputHistoryOmitted_Returns400AndCreatesNoTeam()
        {
            var payload = JsonSerializer.SerializeToNode(BuildTeamSettingDto(), WebJsonOptions)!.AsObject();
            payload.Remove("throughputHistory");

            client.AsSystemAdmin();
            using var content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
            var response = await client.PostAsync("/api/latest/teams", content);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain("throughputHistory"));
                Assert.That(CountTeams(), Is.EqualTo(1));
            }
        }

        private void SeedTeam()
        {
            using var scope = factory.Services.CreateScope();

            var connection = new WorkTrackingSystemConnection
            {
                Name = $"Connection {Guid.NewGuid():N}",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };

            var team = new Team
            {
                Name = $"Team {Guid.NewGuid():N}",
                StoredOn = connection,
                ThroughputHistory = StoredThroughputHistory,
            };

            var teamRepository = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            teamRepository.Add(team);
            teamRepository.Save().GetAwaiter().GetResult();

            seededTeamId = team.Id;
            ownersSeeded.Add((team.Id, OwnerType.Team));
            seededConnectionId = connection.Id;
        }

        private void StoreThroughputHistoryDirectly(int teamId, int throughputHistory)
        {
            using var scope = factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Data.LighthouseAppContext>();
            var team = dbContext.Teams.Single(t => t.Id == teamId);
            team.ThroughputHistory = throughputHistory;
            dbContext.SaveChanges();
        }

        private int CountTeams()
        {
            using var scope = factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Count();
        }

        // A settings save keeps the capacity, with its throughput window and forecast filter, in the capacity's own
        // record, not in the Team's columns.
        private LeafCapacityView StoredCapacity(int teamId)
        {
            using var scope = factory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().ForTeam(UnitId.ForTeam(teamId));
        }

        private Team LoadTeamFromDatabase(int teamId)
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            return repository.GetById(teamId)
                ?? throw new InvalidOperationException($"Team {teamId} not found");
        }

        private TeamSettingDto BuildTeamSettingDto()
        {
            return new TeamSettingDto
            {
                Name = "Throughput Team",
                DataRetrievalValue = "project = TEST",
                WorkTrackingSystemConnectionId = seededConnectionId,
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
                UseFixedDatesForThroughput = false,
                FeatureWIP = 1,
                DoneItemsCutoffDays = 365,
                StateMappings = [],
            };
        }
    }
}
