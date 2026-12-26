using Lighthouse.Backend.Modules.Forecasting.Contracts;
using System.Collections.Concurrent;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>
    /// Where the forecast asks for its numbers, rather than what comes back. The draw source answers by
    /// coordinate, so two draws sharing a coordinate are the same number - and the forecast asks for two
    /// quite different things on a single day of a single Team's work: how much that Team delivered, and
    /// which Feature each delivered item came from.
    ///
    /// Sharing a coordinate between those two would tie a high-delivery day to which Feature received the
    /// work. Nothing about the dates that came out would look wrong.
    /// </summary>
    [TestFixture]
    [Category("epic-5792-dependency-aware-forecasting")]
    [Category("slice-02")]
    public class ForecastDrawCoordinatesTest
    {
        private Mock<IFeatureRepository> featureRepositoryMock;

        private Mock<IForecastThroughput> forecastThroughputMock;

        [SetUp]
        public void Setup()
        {
            featureRepositoryMock = new Mock<IFeatureRepository>();
            forecastThroughputMock = new Mock<IForecastThroughput>();
        }

        [Test]
        public async Task NoTwoDrawsInAForecast_AreAskedForAtTheSamePlace()
        {
            var recorded = await TheCoordinatesAForecastAsksFor();

            var askedForTwice = recorded
                .GroupBy(at => at)
                .Where(sharing => sharing.Count() > 1)
                .Select(sharing => sharing.Key)
                .ToList();

            Assert.That(askedForTwice, Is.Empty,
                "Two draws in one forecast were asked for at the same place, so they are the same number. " +
                $"First of {askedForTwice.Count}: {askedForTwice.FirstOrDefault()}");
        }

        [Test]
        public async Task HowMuchATeamDelivered_IsAskedForSomewhereElseThanWhichFeatureGotIt()
        {
            var recorded = await TheCoordinatesAForecastAsksFor();

            var daysWorkedThrough = recorded
                .GroupBy(at => (at.Trial, at.Team, at.Day))
                .Where(day => day.Count() > 1)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(daysWorkedThrough, Is.Not.Empty,
                    "No simulated day in this fixture drew more than once, so the fixture cannot tell the " +
                    "delivery draw apart from the draws that pick a Feature.");

                Assert.That(
                    daysWorkedThrough.All(day => day.Select(at => at.Ordinal).Distinct().Count() == day.Count()),
                    Is.True,
                    "A simulated day asked for two of its draws at the same position within that day.");
            }
        }

        [Test]
        public async Task EachTeam_IsAskedForItsOwnNumbers()
        {
            var recorded = await TheCoordinatesAForecastAsksFor();

            Assert.That(recorded.Select(at => at.Team).Distinct().Count(), Is.EqualTo(2),
                "The two Teams in this fixture did not draw from two different places, so one Team's numbers " +
                "are the other's.");
        }

        [Test]
        public async Task TeamsStoredUnderOtherIds_AreAskedForTheSameNumbers()
        {
            var here = await TheCoordinatesAForecastAsksFor(firstTeamId: 1, secondTeamId: 2);
            Setup();
            teamsCreated.Clear();
            var onAnotherInstallation = await TheCoordinatesAForecastAsksFor(firstTeamId: 12, secondTeamId: 11);

            Assert.That(onAnotherInstallation.ToHashSet().SetEquals(here), Is.True,
                "Two installations holding the same Teams under different ids drew different numbers, so they show different dates for the same data.");
        }

        private async Task<List<DrawAskedFor>> TheCoordinatesAForecastAsksFor(int firstTeamId = 1, int secondTeamId = 2)
        {
            var recording = new RecordsWhereEveryDrawWasAskedFor();

            var firstTeam = CreateTeam(firstTeamId, "Payments", [2, 1]);
            var secondTeam = CreateTeam(secondTeamId, "Checkout", [2, 1]);

            var features = new List<Feature>
            {
                CreateFeature(1, firstTeam, 6),
                CreateFeature(2, firstTeam, 4),
                CreateFeature(3, secondTeam, 5),
            };

            featureRepositoryMock.Holds(features);

            var portfolio = new Portfolio { Id = 1, Name = "Portfolio" };
            foreach (var held in features)
            {
                held.IsHeldBy(portfolio);
            }
            featureRepositoryMock.Setup(x => x.FeaturesOfUpperUnit(portfolio.Id)).Returns([.. features]);

            var forecastService = new ForecastService(LeafCapacityFromTheTeam.OfNoTeam,
                Mock.Of<ILogger<ForecastService>>(),
                Mock.Of<ILeafUnitCreatedItems>(),
                forecastThroughputMock.Object,
                featureRepositoryMock.Object,
                new Lighthouse.Backend.Tests.TestDoubles.ForecastsKeptOnTheFeatures(featureRepositoryMock.Object),
                Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.IForecastInputFingerprintStore>(),
                new NothingWaitsForAnything(),
                new ForecastSimulation(recording, ForecastSimulationLimits.Default),
                TimeProvider.System,
                UnitsOfTheTeams.Of(teamsCreated));

            await forecastService.UpdateForecastsForPortfolio(portfolio, DateOnly.MinValue);

            return recording.Recorded;
        }

        private readonly List<Team> teamsCreated = [];

        private Team CreateTeam(int id, string name, int[] throughput)
        {
            var team = new Team { Id = id, Name = name, FeatureWIP = 2 };

            var runChart = RunChartDataGenerator.GenerateThroughput(throughput);
            forecastThroughputMock
                .Setup(service => service.StatusOf(team, It.IsAny<Func<DateOnly, ForecastWindow>>(), ThroughputFilterMode.RespectTeamSetting))
                .Returns(new ForecastThroughputStatus(runChart, false, null));

            teamsCreated.Add(team);
            return team;
        }

        private static Feature CreateFeature(int id, Team team, int remainingItems)
            => new(team, remainingItems)
            {
                Id = id,
                Name = $"Feature {id}",
                ReferenceId = $"F-{id}",
            };

        private sealed record DrawAskedFor(int Trial, int Team, int Day, int Ordinal);

        /// <summary>
        /// Answers every draw the same way and writes down where it was asked for. What comes back does not
        /// matter here; only that no two questions share an address.
        ///
        /// The forecast carries out its simulated runs side by side, so what this writes into has to hold up
        /// under several of them at once. A plain list quietly loses entries and throws, and the test that
        /// results reads like a defect in the forecast.
        /// </summary>
        private sealed class RecordsWhereEveryDrawWasAskedFor : IDrawStreamFactory, IDrawStream
        {
            private readonly ConcurrentQueue<DrawAskedFor> recorded = new();

            internal List<DrawAskedFor> Recorded => [.. recorded];

            public long StartingNumber => 0;

            public IDrawStream ForOneRun() => this;

            public int Draw(int trial, int team, int day, int ordinal, int maxExclusive)
            {
                recorded.Enqueue(new DrawAskedFor(trial, team, day, ordinal));

                return 0;
            }
        }
    }
}
