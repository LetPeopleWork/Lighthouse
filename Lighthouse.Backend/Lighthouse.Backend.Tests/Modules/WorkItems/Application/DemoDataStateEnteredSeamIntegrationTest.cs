using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    public class DemoDataStateEnteredSeamIntegrationTest
    {
        private ServicePortHarness harness = null!;

        private IServiceProvider ServiceProvider { get; set; } = null!;

        private ILighthouseClock clock = null!;

        private LighthouseAppContext DatabaseContext => ServiceProvider.GetRequiredService<LighthouseAppContext>();

        [SetUp]
        public void BuildThePort()
        {
            harness = new ServicePortHarness(RegisterWhatTheRefreshAndTheMetricsRead);
            ServiceProvider = harness.NewScope().ServiceProvider;
            clock = ServiceProvider.GetRequiredService<ILighthouseClock>();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task UpdateWorkItemsForTeam_TeamZenithDemoData_DerivesCurrentStateEnteredAtForInProgressItems_IncludingBlockedAndStale()
        {
            var team = await GivenPersistedDemoTeam("Team Zenith");

            var subject = CreateSubject(team).BuildTeamRefresh();

            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var blockedItemService = new BlockedItemService(new RuleEvaluator<WorkItem>(), new WorkItemFieldProvider());
            var inProgressItems = LoadInProgressItems(team);
            var blockedAndStale = inProgressItems.SingleOrDefault(wi => blockedItemService.IsBlocked(wi, team));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(inProgressItems, Is.Not.Empty);
                Assert.That(inProgressItems, Has.All.Matches<WorkItem>(wi => wi.CurrentStateEnteredAt != null),
                    "Every in-progress demo item must carry a derived CurrentStateEnteredAt sourced from the StateEnteredDate column.");
                Assert.That(blockedAndStale, Is.Not.Null,
                    "Team Zenith must contain a blocked in-progress demo item so the E2E can prove blocked-excludes-stale.");
                Assert.That(blockedAndStale!.CurrentStateEnteredAt!.Value.Date, Is.LessThanOrEqualTo(clock.TodayAsUtcMidnight.AddDays(-7)),
                    "The blocked in-progress demo item must be clearly stale (entered its state well over a week ago).");
            }
        }

        [Test]
        public async Task DemoScenarioZero_EveryCompletedItem_HasInterpolatedJourney_SoLastDoingStatePaceBandEqualsCycleTimePercentiles()
        {
            var demoFactory = new DemoDataFactory(GetWorkTrackingSystemFactory(), clock);
            var connection = await GivenPersistedDemoConnection(demoFactory);
            var team = await GivenPersistedDemoTeam(demoFactory, connection, "Team Zenith");
            var portfolio = await GivenPersistedDemoPortfolio(demoFactory, connection, "Project Apollo");

            var refresh = CreateSubject(team);
            await refresh.BuildTeamRefresh().UpdateWorkItemsForTeam(team.OnItsConnection());
            await refresh.BuildPortfolioRefresh().UpdateFeaturesForPortfolio(portfolio.OnItsConnection());
            await StoredItemHolders.GiveEachClaimedItemItsHolder(DatabaseContext);

            var windowStart = clock.TodayAsUtcMidnight.AddDays(-90);
            var windowEnd = clock.TodayAsUtcMidnight;

            var teamBands = GetUnitMetrics().AgeInStatePercentiles(team, windowStart, windowEnd).ToList();
            var teamCycleTime = GetUnitMetrics().CycleTimePercentiles(team, windowStart, windowEnd).ToList();

            var portfolioBands = GetUnitMetrics().AgeInStatePercentiles(portfolio, windowStart, windowEnd).ToList();
            var portfolioCycleTime = GetUnitMetrics().CycleTimePercentiles(portfolio, windowStart, windowEnd).ToList();

            using (Assert.EnterMultipleScope())
            {
                AssertRisingBandsExist(teamBands, "Team Zenith");
                AssertRisingBandsExist(portfolioBands, "Project Apollo");

                AssertLastDoingStateMatchesCycleTime(teamBands, teamCycleTime, team.DoingStates[^1], "Team Zenith");
                AssertLastDoingStateMatchesCycleTime(portfolioBands, portfolioCycleTime, portfolio.DoingStates[^1], "Project Apollo");
            }
        }

        private static void AssertLastDoingStateMatchesCycleTime(
            IReadOnlyList<AgeInStatePercentilesDto> bands,
            IReadOnlyList<PercentileValue> cycleTimePercentiles,
            string lastDoingState,
            string owner)
        {
            var lastStateBand = bands.SingleOrDefault(band => band.State == lastDoingState);

            Assert.That(lastStateBand, Is.Not.Null,
                $"{owner} must expose a pace band for its final Doing state '{lastDoingState}'; every completed item must traverse it so its population matches the cycle-time population.");

            var bandByPercentile = lastStateBand!.Percentiles.ToDictionary(p => p.Percentile, p => p.Value);

            foreach (var cycleTimePercentile in cycleTimePercentiles)
            {
                Assert.That(bandByPercentile, Does.ContainKey(cycleTimePercentile.Percentile));
                Assert.That(bandByPercentile[cycleTimePercentile.Percentile], Is.EqualTo(cycleTimePercentile.Value),
                    $"{owner}: cumulative age at exit of the final Doing state '{lastDoingState}' equals ClosedDate − StartedDate = cycle time, so the {cycleTimePercentile.Percentile}th pace-band value must equal the {cycleTimePercentile.Percentile}th cycle-time value exactly.");
            }
        }

        private static void AssertRisingBandsExist(IReadOnlyList<AgeInStatePercentilesDto> bands, string owner)
        {
            var populatedBands = bands.Where(band => band.Percentiles.Any(p => p.Value > 0)).ToList();

            Assert.That(populatedBands, Is.Not.Empty,
                $"{owner} demo data must expose at least one state with a non-empty pace band; an empty result means completed demo items have no multi-state exit transitions.");

            Assert.That(populatedBands, Has.All.Matches<AgeInStatePercentilesDto>(IsMonotonicallyRising),
                $"{owner} pace bands must rise monotonically across percentiles, reflecting cumulative age at state exit.");
        }

        private static bool IsMonotonicallyRising(AgeInStatePercentilesDto? band)
        {
            if (band is null)
            {
                return false;
            }

            var orderedByPercentile = band.Percentiles.OrderBy(p => p.Percentile).Select(p => p.Value).ToList();
            return orderedByPercentile.Zip(orderedByPercentile.Skip(1), (lower, higher) => higher >= lower).All(rising => rising);
        }

        private async Task<Team> GivenPersistedDemoTeam(string teamName)
        {
            var demoFactory = new DemoDataFactory(GetWorkTrackingSystemFactory(), clock);
            var team = demoFactory.CreateDemoTeam(teamName);
            team.StoredOn = demoFactory.CreateDemoWorkTrackingSystemConnection();

            var teamRepository = new TeamRepository(DatabaseContext, Mock.Of<ILogger<TeamRepository>>());
            teamRepository.Add(team);
            await teamRepository.Save();

            return team;
        }

        private async Task<WorkTrackingSystemConnection> GivenPersistedDemoConnection(DemoDataFactory demoFactory)
        {
            var connection = demoFactory.CreateDemoWorkTrackingSystemConnection();

            var connectionRepository = new WorkTrackingSystemConnectionRepository(DatabaseContext, Mock.Of<ILogger<WorkTrackingSystemConnectionRepository>>());
            connectionRepository.Add(connection);
            await connectionRepository.Save();

            return connection;
        }

        private async Task<Team> GivenPersistedDemoTeam(DemoDataFactory demoFactory, WorkTrackingSystemConnection connection, string teamName)
        {
            var team = demoFactory.CreateDemoTeam(teamName);
            team.StoredOn = connection;
            team.WorkTrackingSystemConnectionId = connection.Id;

            var teamRepository = new TeamRepository(DatabaseContext, Mock.Of<ILogger<TeamRepository>>());
            teamRepository.Add(team);
            await teamRepository.Save();

            return team;
        }

        private async Task<Portfolio> GivenPersistedDemoPortfolio(DemoDataFactory demoFactory, WorkTrackingSystemConnection connection, string portfolioName)
        {
            var portfolio = demoFactory.CreateDemoProject(portfolioName);
            portfolio.StoredOn = connection;
            portfolio.WorkTrackingSystemConnectionId = connection.Id;

            var portfolioRepository = new PortfolioRepository(DatabaseContext, Mock.Of<ILogger<PortfolioRepository>>());
            portfolioRepository.Add(portfolio);
            await portfolioRepository.Save();

            return portfolio;
        }

        private List<WorkItem> LoadInProgressItems(Team team)
        {
            var workItemRepository = new WorkItemRepository(DatabaseContext, Mock.Of<ILogger<WorkItemRepository>>());
            return workItemRepository
                .ItemsOfTeam(team.Id).Where(wi => wi.StateCategory == StateCategories.Doing)
                .ToList();
        }

        private static void RegisterWhatTheRefreshAndTheMetricsRead(IServiceCollection services)
        {
            services.AddSingleton<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IFeatureRepository>(provider => new FeatureRepository(
                provider.GetRequiredService<LighthouseAppContext>(), FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>()));
            services.AddScoped(_ => Mock.Of<IAppSettingService>(settings =>
                settings.GetFeatureRefreshSettings() == new RefreshSettings { Interval = 60 }
                && settings.GetTeamDataRefreshSettings() == new RefreshSettings { Interval = 60 }));
            services.AddScoped(_ => Mock.Of<IDomainEventDispatcher>());
            services.AddScoped(_ => Mock.Of<ILicenseService>());
            services.AddMetricsServices();
        }

        private IWorkTrackingSystemFactory GetWorkTrackingSystemFactory()
        {
            return ServiceProvider.GetRequiredService<IWorkTrackingSystemFactory>();
        }

        private IUnitMetrics GetUnitMetrics()
        {
            return ServiceProvider.GetRequiredService<IUnitMetrics>();
        }

        private WorkItemRefreshTestBuilder CreateSubject(IWorkItemQueryOwner owner)
        {
            var realConnector = new CsvWorkTrackingConnector(Mock.Of<ILogger<CsvWorkTrackingConnector>>());

            return new WorkItemRefreshTestBuilder()
                .WithConnector(realConnector)
                .WithClock(clock)
                .WithFeatureRepository(new FeatureRepository(DatabaseContext, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>()))
                .WithWorkItemRepository(new WorkItemRepository(DatabaseContext, Mock.Of<ILogger<WorkItemRepository>>()))
                .WithStateTransitionRepository(new WorkItemStateTransitionRepository(DatabaseContext, Mock.Of<ILogger<WorkItemStateTransitionRepository>>()))
                .WithFeatureStateTransitionRepository(new FeatureStateTransitionRepository(DatabaseContext, Mock.Of<ILogger<FeatureStateTransitionRepository>>()));
        }
    }
}
