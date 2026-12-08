using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>
    /// A simulated run ends when the work is done, when nothing is left that anybody could start, or when it
    /// reaches the ceiling on how many days one run may cover. That ceiling is the forecast horizon: work
    /// that would take longer reads as beyond it rather than tying up a background thread for years of
    /// simulated days.
    ///
    /// The limits are handed in rather than fixed, so this can be shown in a fraction of a second on a run
    /// covering a few dozen days instead of the five years production allows.
    /// </summary>
    [TestFixture]
    [Category("epic-5792-dependency-aware-forecasting")]
    [Category("slice-02")]
    public class ForecastRunThatCannotEndTest
    {
        private const int TheMostDaysOneRunMayCover = 25;

        private const int TheRunsAForecastMakes = 5;

        // The leading space keeps a count of 5 from matching inside 15 or 25.
        private static readonly string EveryRunReachedTheHorizon =
            $" {TheRunsAForecastMakes} simulated runs reached the horizon of {TheMostDaysOneRunMayCover} simulated days";

        private const int TheFirstTeam = 0;

        private const int TheSecondTeam = 1;

        private static readonly string[] OnlyTheSecondTeam = ["Team 2"];

        private static readonly string[] BothTeamsInNameOrder = ["Team 1", "Team 2"];

        private Mock<IFeatureRepository> featureRepositoryMock;

        private Mock<ITeamMetricsService> teamMetricsServiceMock;

        private Mock<ILogger<ForecastService>> logger;

        [SetUp]
        public void Setup()
        {
            featureRepositoryMock = new Mock<IFeatureRepository>();
            teamMetricsServiceMock = new Mock<ITeamMetricsService>();
            logger = new Mock<ILogger<ForecastService>>();
        }

        [Test]
        public async Task ARunThatReachesTheCeiling_CountsAsBeyondTheHorizonAndIsNoError()
        {
            var forecast = await TheForecastOfAPortfolioOneTeamCannotGetThrough();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatWasLoggedAt(LogLevel.Error), Is.Empty,
                    "Work that takes longer than the horizon is an ordinary answer, yet it was logged as an error.");

                Assert.That(WhatWasLoggedAt(LogLevel.Debug).Any(reported => reported.Contains(EveryRunReachedTheHorizon, StringComparison.Ordinal)), Is.True,
                    "Nothing at Debug says how many runs reached the horizon. " +
                    $"Reported: {string.Join(" | ", WhatWasLoggedAt(LogLevel.Debug))}");

                Assert.That(ForecastsArrangedForTheFeatures.Of(forecast.TheSlowOne).Completion().TotalTrials, Is.EqualTo(TheRunsAForecastMakes),
                    "The runs that gave up on the Feature nobody could get through were dropped from its count, " +
                    "so none of its percentiles can say it lies beyond the horizon.");

                Assert.That(ForecastsArrangedForTheFeatures.Of(forecast.TheOrdinaryOne).Completion().GetProbability(85), Is.GreaterThan(0),
                    "The Portfolio's other Feature lost its forecast because a different Team could not finish.");
            }
        }

        /// <summary>
        /// One run ends one way, so a forecast holds both kinds only when some of its runs reached the horizon
        /// and others had nothing left to start. That is a state a fixture cannot reach on purpose without
        /// tuning it to one exact draw, so it is asserted here on the thing that collects them.
        ///
        /// It matters because only the runs with nothing left to start are reported, in a line that tells an
        /// operator to go and find a circle. Naming a merely slow Team in it sends them hunting for a circle
        /// that Team is not in.
        /// </summary>
        [Test]
        public void ATeamThatMerelyReachedTheHorizon_IsNotNamedAmongTheOnesCaughtInACircle()
        {
            var plan = APlanForTwoTeams(out var state);

            var whatWentWrong = new WhatTheRunsCouldNotFinish();

            LeaveOnly(TheFirstTeam, state, plan);
            whatWentWrong.Note(HowTheRunEnded.ReachedTheHorizon, plan, state);

            state.StartAgain();
            LeaveOnly(TheSecondTeam, state, plan);
            whatWentWrong.Note(HowTheRunEnded.NothingLeftCouldBeStarted, plan, state);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whatWentWrong.TeamsCaughtInACircle, Is.EqualTo(OnlyTheSecondTeam),
                    "A Team that merely reached the horizon was named as caught in a circle.");

                Assert.That(whatWentWrong.RunsThatReachedTheHorizon, Is.EqualTo(1));
                Assert.That(whatWentWrong.RunsGivenUpOn, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task AForecastWhoseEveryRunFinishes_SaysNothingAboutTheHorizon()
        {
            var ordinary = CreateTeam(2, [3, 4, 2, 5, 3]);
            var feature = CreateFeature(2, "F-2", ordinary, 5);
            var features = new List<Feature> { feature };
            featureRepositoryMock.Holds(features);

            var portfolio = new Portfolio { Id = 1, Name = "Portfolio" };
            foreach (var held in features)
            {
                held.IsHeldBy(portfolio);
            }
            featureRepositoryMock.Setup(x => x.FeaturesOfPortfolio(portfolio.Id)).Returns([.. features]);

            await AForecastService().UpdateForecastsForPortfolio(portfolio, DateOnly.MinValue);

            Assert.That(WhatWasLoggedAt(LogLevel.Debug).Where(reported => reported.Contains("reached the horizon", StringComparison.Ordinal)), Is.Empty,
                "A forecast in which every run finished still reported runs reaching the horizon.");
        }

        /// <summary>
        /// Each worker collects what its own runs left behind, and the forecast reports the sum of them, so
        /// no worker's share may be lost or subtracted on the way, and the Teams are named in a fixed order.
        /// </summary>
        [Test]
        public void WhatEveryWorkerCollected_AddsUpToOneAccountOfTheWholeForecast()
        {
            var plan = APlanForTwoTeams(out var state);

            var firstWorker = new WhatTheRunsCouldNotFinish();
            LeaveOnly(TheSecondTeam, state, plan);
            firstWorker.Note(HowTheRunEnded.NothingLeftCouldBeStarted, plan, state);
            firstWorker.Note(HowTheRunEnded.ReachedTheHorizon, plan, state);

            var secondWorker = new WhatTheRunsCouldNotFinish();
            state.StartAgain();
            LeaveOnly(TheFirstTeam, state, plan);
            secondWorker.Note(HowTheRunEnded.NothingLeftCouldBeStarted, plan, state);
            secondWorker.Note(HowTheRunEnded.ReachedTheHorizon, plan, state);

            var all = WhatTheRunsCouldNotFinish.AllOf([firstWorker, secondWorker]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(all.RunsGivenUpOn, Is.EqualTo(2));
                Assert.That(all.RunsThatReachedTheHorizon, Is.EqualTo(2));
                Assert.That(all.TeamsCaughtInACircle, Is.EqualTo(BothTeamsInNameOrder));
            }
        }

        private ForecastService AForecastService()
            => new(
                LeafCapacityFromTheTeam.OfNoTeam,
                new RandomNumberService(),
                logger.Object,
                teamMetricsServiceMock.Object,
                featureRepositoryMock.Object,
                new Lighthouse.Backend.Tests.TestDoubles.ForecastsKeptOnTheFeatures(featureRepositoryMock.Object),
                Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.IForecastInputFingerprintStore>(),
                new NothingWaitsForAnything(),
                new ForecastSimulation(
                    new DrawsFromAPinnedStartingNumber(4242),
                    new ForecastSimulationLimits(Trials: TheRunsAForecastMakes, MostDaysOneSimulatedRunMayCover: TheMostDaysOneRunMayCover)),
                TimeProvider.System,
                UnitsOfTheTeams.Of(teamsCreated));

        /// <summary>Works every other Team's rows down to nothing, so only the one named still has work.</summary>
        private static void LeaveOnly(int teamIndex, TrialState state, ForecastRunPlan plan)
        {
            for (var row = 0; row < plan.RowCount; row++)
            {
                while (plan.TeamOf(row) != teamIndex && state.ReadyToBeWorkedOn(row, today: 1))
                {
                    state.CloseOneItemOf(row, today: 1);
                }
            }
        }

        private ForecastRunPlan APlanForTwoTeams(out TrialState state)
        {
            var first = CreateTeam(1, [1]);
            var second = CreateTeam(2, [1]);

            var rows = new List<SimulationResult>
            {
                new(first, CreateFeature(1, "F-1", first, 2), 2),
                new(second, CreateFeature(2, "F-2", second, 2), 2),
            };

            var plan = ForecastRunPlan.For(
                rows,
                new Dictionary<int, RunChartData>
                {
                    [first.Id] = ThroughputOf(first),
                    [second.Id] = ThroughputOf(second),
                },
                FeatureWipOfTheTeams.In(rows),
                ForecastWaits.Nothing);

            state = new TrialState(plan);

            return plan;
        }

        private RunChartData ThroughputOf(Team team)
            => teamMetricsServiceMock.Object.GetForecastThroughputStatus(team, team.GetThroughputSettings, team.ForecastFilterRuleSetJson, ThroughputFilterMode.RespectTeamSetting).Throughput;

        private async Task<(Feature TheSlowOne, Feature TheOrdinaryOne)> TheForecastOfAPortfolioOneTeamCannotGetThrough()
        {
            // One item every ten days, against forty items left: this Team needs some four hundred days and
            // is given twenty-five.
            var barelyMoving = CreateTeam(1, [1, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
            var ordinary = CreateTeam(2, [3, 4, 2, 5, 3]);

            var theSlowOne = CreateFeature(1, "F-1", barelyMoving, 40);
            var theOrdinaryOne = CreateFeature(2, "F-2", ordinary, 5);

            var features = new List<Feature> { theSlowOne, theOrdinaryOne };

            featureRepositoryMock.Holds(features);

            var portfolio = new Portfolio { Id = 1, Name = "Portfolio" };
            foreach (var held in features)
            {
                held.IsHeldBy(portfolio);
            }
            featureRepositoryMock.Setup(x => x.FeaturesOfPortfolio(portfolio.Id)).Returns([.. features]);

            await AForecastService().UpdateForecastsForPortfolio(portfolio, DateOnly.MinValue);

            return (theSlowOne, theOrdinaryOne);
        }

        private List<string> WhatWasLoggedAt(LogLevel level)
            => logger.Invocations
                .Where(invocation => invocation.Arguments.Contains(level))
                .Select(invocation => string.Join(" ", invocation.Arguments.Select(argument => argument?.ToString() ?? string.Empty)))
                .ToList();

        private readonly List<Team> teamsCreated = [];

        private Team CreateTeam(int id, int[] throughput)
        {
            var team = new Team { Id = id, Name = $"Team {id}", FeatureWIP = 1 };

            var runChart = new RunChartData(RunChartDataGenerator.GenerateRunChartData(throughput));
            teamMetricsServiceMock
                .Setup(service => service.GetForecastThroughputStatus(team, It.IsAny<Func<DateOnly, ThroughputSettings>>(), It.IsAny<string?>(), ThroughputFilterMode.RespectTeamSetting))
                .Returns(new ForecastThroughputStatus(runChart, false, null));

            teamsCreated.Add(team);
            return team;
        }

        private static Feature CreateFeature(int id, string referenceId, Team team, int remainingItems)
            => new(team, remainingItems)
            {
                Id = id,
                Name = referenceId,
                ReferenceId = referenceId,
            };
    }
}
