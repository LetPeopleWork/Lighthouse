using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.API.Integration
{
    public abstract class RecurringBlackoutRulesTestBase : IntegrationFixture
    {
        protected const int WorkingDaysAtAllPercentiles = 10;

        private TestWebApplicationFactory<Program> rootFactory = null!;

        protected WebApplicationFactory<Program> Factory { get; private set; } = null!;

        protected HttpClient Client { get; private set; } = null!;

        protected Mock<IForecastService> ForecastServiceMock { get; private set; } = null!;

        protected Mock<IHowManySimulation> HowManySimulationMock { get; private set; } = null!;

        protected Mock<IForecastThroughput> ForecastThroughputMock { get; private set; } = null!;

        protected Mock<IUpperUnitItems> UpperUnitItemsMock { get; private set; } = null!;

        protected Mock<ILicenseService> LicenseServiceMock { get; private set; } = null!;

        protected int SeededTeamId { get; private set; }

        protected DateTime Today => Factory.Services.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;

        [OneTimeSetUp]
        public void StartTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeSetUp);

            rootFactory = new TestWebApplicationFactory<Program>();

            Factory = TestWebApplicationFactory<Program>.WithTestAuthentication(rootFactory)
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<IForecastService>();
                        services.AddScoped(_ => ForecastServiceMock.Object);
                        services.RemoveAll<IHowManySimulation>();
                        services.AddScoped(_ => HowManySimulationMock.Object);
                        services.RemoveAll<IForecastThroughput>();
                        services.AddScoped(_ => ForecastThroughputMock.Object);
                        services.RemoveAll<IUpperUnitItems>();
                        services.AddScoped(_ => UpperUnitItemsMock.Object);
                        services.RemoveAll<ILicenseService>();
                        services.AddScoped(_ => LicenseServiceMock.Object);
                    });
                });
        }

        [SetUp]
        public void PrepareTheHostForTheTest()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            ForecastServiceMock = ForecastServiceDoubles.AnsweringComputed();
            ForecastServiceMock
                .Setup(s => s.When(It.IsAny<Team>(), It.IsAny<int>(), It.IsAny<ThroughputFilterMode>()))
                .ReturnsAsync(ForecastCompletingInWorkingDays(WorkingDaysAtAllPercentiles));

            HowManySimulationMock = new Mock<IHowManySimulation>();

            ForecastThroughputMock = new Mock<IForecastThroughput>();
            ForecastThroughputMock
                .Setup(s => s.StatusOf(It.IsAny<Team>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(new Throughput([]), false, null));

            UpperUnitItemsMock = new Mock<IUpperUnitItems>();

            LicenseServiceMock = new Mock<ILicenseService>();
            LicenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);

            rootFactory.Clock.Reset();
            rootFactory.UseFreshDatabase();
            Factory.ForgetTheCachedMetrics();

            Client = Factory.CreateClient();

            using var setupScope = Factory.Services.CreateScope();
            var dbContext = setupScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Database.EnsureCreated();

            SeededTeamId = SeedTeam();
        }

        [TearDown]
        public async Task LeaveTheHostIdle()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            try
            {
                await SharedHostTearDown.LeaveTheHostIdleOrFail(Factory.Services);
            }
            finally
            {
                await SharedHostCleanup.ForgetOwners(Factory.Services, [(SeededTeamId, OwnerType.Team)]);

                using (var teardownScope = Factory.Services.CreateScope())
                {
                    var dbContext = teardownScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                    await dbContext.Database.EnsureDeletedAsync();
                }

                Client.Dispose();
            }
        }

        [OneTimeTearDown]
        public void StopTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeTearDown);

            Factory?.Dispose();
            rootFactory?.Dispose();
        }

        protected void ConfigureOneOffBlackoutPeriod(DateOnly start, DateOnly end)
        {
            using var scope = Factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IBlackoutPeriodStore>();
            repository.Add(new BlackoutPeriod(start, end, "Company shutdown"));
            repository.Save().GetAwaiter().GetResult();
        }

        protected static WhenForecast ForecastCompletingInWorkingDays(int workingDays)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[workingDays] = 100;
            return new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true };
        }

        private int SeedTeam()
        {
            using var scope = Factory.Services.CreateScope();
            var teamRepository = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();

            var connection = new WorkTrackingSystemConnection
            {
                Name = $"Connection {Guid.NewGuid():N}",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };
            var team = new Team { Name = $"Team {Guid.NewGuid():N}", StoredOn = connection };
            teamRepository.Add(team);
            teamRepository.Save().GetAwaiter().GetResult();

            return team.Id;
        }
    }
}
