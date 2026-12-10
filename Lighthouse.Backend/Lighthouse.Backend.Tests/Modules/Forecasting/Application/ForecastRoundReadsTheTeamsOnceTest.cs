using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    // Reading every Team with its connection, options and field definitions is the costly part of a forecast
    // round, so a round asks for the Teams once and a manual forecast, which is handed its Team, never asks.
    public class ForecastRoundReadsTheTeamsOnceTest
    {
        private Mock<IFeatureRepository> featureRepositoryMock;
        private Mock<ITeamMetricsService> teamMetricsServiceMock;
        private Mock<IUnitReader> unitReaderMock;

        private readonly List<Team> teamsCreated = [];

        private int idCounter;

        [SetUp]
        public void Setup()
        {
            featureRepositoryMock = new Mock<IFeatureRepository>();
            teamMetricsServiceMock = new Mock<ITeamMetricsService>();
            teamsCreated.Clear();
            idCounter = 1;
        }

        [Test]
        public async Task PortfolioRound_WithChangedInputsOverTwoTeams_AsksForAllTeamsOnceAndForecastsEachTeamsWork()
        {
            var subject = CreateSubject();
            var feature = SetupFeature((CreateTeam([1, 3]), 3), (CreateTeam([2, 4]), 5));
            var portfolio = CreatePortfolio(feature);

            var outcome = await subject.UpdateForecastsForPortfolio(portfolio, DateOnly.MinValue);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<ForecastRunOutcome.Computed>(), "The round must really simulate, or it says nothing about the reads of a simulating round.");
                Assert.That(ForecastsArrangedForTheFeatures.CompletionRowsOf(feature), Has.Count.EqualTo(2), "Each of the two Teams working on the Feature must get its own forecast, or a round that lost its Teams would pass.");
                unitReaderMock.Verify(units => units.AllTeams(), Times.Once(), "A round must ask for all Teams once; every further ask re-reads each Team with its connection, options and field definitions.");
            }
        }

        [Test]
        public async Task ManualForecast_ForOneTeam_NeverAsksForAllTeamsAndStillRunsItsTrials()
        {
            var subject = CreateSubject();
            var team = CreateTeam([1, 3]);

            var forecast = await subject.When(team, 4);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.TotalTrials, Is.EqualTo(ForecastSimulationLimits.Default.Trials), "The manual forecast must still run its trials for the Team it was handed.");
                unitReaderMock.Verify(units => units.AllTeams(), Times.Never(), "A manual forecast is handed its Team, so reading every Team of the instance is cost with no use.");
            }
        }

        private ForecastService CreateSubject()
        {
            unitReaderMock = Mock.Get(UnitsOfTheTeams.Of(teamsCreated));

            return new ForecastService(
                LeafCapacityFromTheTeam.OfNoTeam,
                new RandomNumberService(),
                Mock.Of<ILogger<ForecastService>>(),
                teamMetricsServiceMock.Object,
                featureRepositoryMock.Object,
                new ForecastsKeptOnTheFeatures(featureRepositoryMock.Object),
                Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.IForecastInputFingerprintStore>(),
                new NothingWaitsForAnything(),
                new ForecastSimulation(new DrawsAfreshEveryTime(), ForecastSimulationLimits.Default),
                TimeProvider.System,
                unitReaderMock.Object);
        }

        private Team CreateTeam(int[] throughput)
        {
            var team = new Team
            {
                Name = $"Team {idCounter}",
                FeatureWIP = 1,
                Id = idCounter++,
            };

            var runChart = new RunChartData(RunChartDataGenerator.GenerateRunChartData(throughput));
            teamMetricsServiceMock
                .Setup(x => x.GetForecastThroughputStatus(team, It.IsAny<Func<DateOnly, ThroughputSettings>>(), It.IsAny<string?>(), ThroughputFilterMode.RespectTeamSetting))
                .Returns(new ForecastThroughputStatus(runChart, false, null));

            teamsCreated.Add(team);
            return team;
        }

        private Feature SetupFeature(params (Team team, int remainingItems)[] work)
        {
            var feature = new Feature(work.Select(w => (w.team, w.remainingItems, w.remainingItems)))
            {
                Id = idCounter,
                ReferenceId = $"{idCounter++}",
            };

            featureRepositoryMock.Holds([feature]);

            return feature;
        }

        private Portfolio CreatePortfolio(params Feature[] features)
        {
            var portfolio = new Portfolio
            {
                Name = "Portfolio",
                Id = idCounter++,
                UpdateTime = TestToday.FrozenNow.UtcDateTime,
            };

            foreach (var held in features)
            {
                held.IsHeldBy(portfolio);
            }

            featureRepositoryMock.Setup(x => x.FeaturesOfPortfolio(portfolio.Id)).Returns([.. features]);

            return portfolio;
        }
    }
}
