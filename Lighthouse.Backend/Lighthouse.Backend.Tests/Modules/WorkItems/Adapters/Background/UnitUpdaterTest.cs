using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Background
{
    public class UnitUpdaterTest
    {
        private const int TeamsRefreshAfterMinutes = 360;

        private const int PortfoliosRefreshAfterMinutes = 120;

        private static readonly string[] WhatAScheduledRoundLogs =
        [
            "Start Executing Background Service for Leaf",
            "Starting Update for Leaf",
            "Done Updating Leaf - Waiting 60 Minutes till next execution",
            "Stopping Executing Background Service for Leaf",
            "Start Executing Background Service for FeatureLevel",
            "Stopping Executing Background Service for FeatureLevel",
        ];

        private readonly FakeTimeProvider time = new(new DateTimeOffset(2025, 3, 14, 9, 30, 0, TimeSpan.Zero));

        private Mock<IUnitRefreshSteps> leafSteps;
        private Mock<IUnitRefreshSteps> featureLevelSteps;
        private Mock<IRepository<Team>> teams;
        private Mock<IRepository<Portfolio>> portfolios;
        private Mock<IServiceScopeFactory> scopeFactory;
        private Mock<ILogger<UnitUpdater>> logger;

        private DateTime Now => time.GetUtcNow().UtcDateTime;

        [SetUp]
        public void SetUp()
        {
            logger = new Mock<ILogger<UnitUpdater>>();
            leafSteps = StepsFor(LevelRole.Leaf);
            featureLevelSteps = StepsFor(LevelRole.FeatureLevel);
            teams = new Mock<IRepository<Team>>();
            teams.Setup(x => x.GetAll()).Returns([]);
            portfolios = new Mock<IRepository<Portfolio>>();
            portfolios.Setup(x => x.GetAll()).Returns([]);

            var appSettings = new Mock<IAppSettingService>();
            appSettings.Setup(x => x.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { StartDelay = 0, Interval = 60, RefreshAfter = TeamsRefreshAfterMinutes });
            appSettings.Setup(x => x.GetFeatureRefreshSettings()).Returns(new RefreshSettings { StartDelay = 0, Interval = 60, RefreshAfter = PortfoliosRefreshAfterMinutes });

            var services = new Mock<IServiceProvider>();
            services.Setup(x => x.GetService(typeof(IRepository<Team>))).Returns(teams.Object);
            services.Setup(x => x.GetService(typeof(IRepository<Portfolio>))).Returns(portfolios.Object);
            services.Setup(x => x.GetService(typeof(IAppSettingService))).Returns(appSettings.Object);

            var scope = new Mock<IServiceScope>();
            scope.SetupGet(x => x.ServiceProvider).Returns(services.Object);
            scopeFactory = new Mock<IServiceScopeFactory>();
            scopeFactory.Setup(x => x.CreateScope()).Returns(scope.Object);
        }

        [Test]
        public void TriggerUpdate_ATeam_RunsTheLeafStepsForItsNumberOnly()
        {
            CreateSubject(leafSteps, featureLevelSteps).TriggerUpdate(UnitId.ForTeam(5));

            using (Assert.EnterMultipleScope())
            {
                leafSteps.Verify(x => x.TriggerUpdate(5), Times.Once);
                featureLevelSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public void TriggerUpdate_APortfolio_RunsTheFeatureLevelStepsForItsNumberOnly()
        {
            CreateSubject(leafSteps, featureLevelSteps).TriggerUpdate(UnitId.ForPortfolio(8));

            using (Assert.EnterMultipleScope())
            {
                featureLevelSteps.Verify(x => x.TriggerUpdate(8), Times.Once);
                leafSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public void TriggerUpdate_NoStepsRegisteredForTheUnitsLevel_IsRefusedNamingTheLevel()
        {
            var subject = CreateSubject(leafSteps);

            var refusal = Assert.Throws<InvalidOperationException>(() => subject.TriggerUpdate(UnitId.ForPortfolio(8)));

            Assert.That(refusal.Message, Is.EqualTo("No refresh steps are registered for the FeatureLevel level, so its units cannot refresh. Register exactly one IUnitRefreshSteps whose Role is FeatureLevel."));
        }

        [Test]
        public async Task Schedule_RefreshesTheUnitsOfEachLevelWhoseDataIsDueByThatLevelsSettings()
        {
            var dueTeam = TeamUpdated(Now.AddMinutes(-TeamsRefreshAfterMinutes), id: 1);
            var freshTeam = TeamUpdated(Now.AddMinutes(-TeamsRefreshAfterMinutes + 1), id: 2);
            var duePortfolio = PortfolioUpdated(Now.AddMinutes(-PortfoliosRefreshAfterMinutes), id: 3);
            var freshPortfolio = PortfolioUpdated(Now.AddMinutes(-PortfoliosRefreshAfterMinutes + 1), id: 4);
            teams.Setup(x => x.GetAll()).Returns([dueTeam, freshTeam]);
            portfolios.Setup(x => x.GetAll()).Returns([duePortfolio, freshPortfolio]);
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() =>
            {
                leafSteps.Verify(x => x.TriggerUpdate(dueTeam.Id), Times.Once);
                featureLevelSteps.Verify(x => x.TriggerUpdate(duePortfolio.Id), Times.Once);
            });
            await subject.StopAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                leafSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Once);
                featureLevelSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Once);
                Assert.That(Logged(LogLevel.Information), Is.SupersetOf(WhatAScheduledRoundLogs));
                Assert.That(Logged(LogLevel.Debug), Does.Contain("Last Refresh of Team 1 was 360 Minutes ago - Update should happen after 360 Minutes"));
            }
        }

        [Test]
        public async Task Schedule_ARoundThatFails_IsLoggedAndTheNextRoundStillRuns()
        {
            teams.Setup(x => x.GetAll()).Throws(new InvalidOperationException("the database is away"));
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() => teams.Verify(x => x.GetAll(), Times.AtLeastOnce));
            await AdvanceTimeUntil(() => teams.Invocations.Count(i => i.Method.Name == nameof(IRepository<Team>.GetAll)) >= 2);
            await subject.StopAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Logged(LogLevel.Error), Has.Some.StartsWith("An exception occured: System.InvalidOperationException: the database is away"));
                Assert.That(subject.ExecuteTask?.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                Assert.That(Logged(LogLevel.Information), Does.Contain("Stopping Executing Background Service for Leaf"));
            }
        }

        [Test]
        public async Task Schedule_ALeafRoundThatFails_TheFeatureLevelStillRunsItsRound()
        {
            teams.Setup(x => x.GetAll()).Throws(new InvalidOperationException("the database is away"));
            var duePortfolio = PortfolioUpdated(Now.AddMinutes(-PortfoliosRefreshAfterMinutes), id: 3);
            portfolios.Setup(x => x.GetAll()).Returns([duePortfolio]);
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() => featureLevelSteps.Verify(x => x.TriggerUpdate(duePortfolio.Id), Times.Once));
            await subject.StopAsync(CancellationToken.None);

            leafSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task Schedule_ARoundThatFails_IsNotTriedAgainBeforeTheLevelsIntervalHasPassed()
        {
            teams.Setup(x => x.GetAll()).Throws(new InvalidOperationException("the database is away"));
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() => teams.Verify(x => x.GetAll(), Times.AtLeastOnce));
            var firstAttempt = time.GetUtcNow();
            await AdvanceTimeUntil(() => teams.Invocations.Count(i => i.Method.Name == nameof(IRepository<Team>.GetAll)) >= 2);
            var secondAttempt = time.GetUtcNow();
            await subject.StopAsync(CancellationToken.None);

            Assert.That(secondAttempt - firstAttempt, Is.GreaterThanOrEqualTo(TimeSpan.FromMinutes(60)));
        }

        private UnitUpdater CreateSubject(params Mock<IUnitRefreshSteps>[] steps)
            => new([.. steps.Select(step => step.Object)], scopeFactory.Object, time, logger.Object);

        private List<string> Logged(LogLevel level)
            => [.. logger.Invocations.Where(i => i.Arguments[0] is LogLevel actual && actual == level).Select(i => i.Arguments[2]?.ToString() ?? string.Empty)];

        private static Mock<IUnitRefreshSteps> StepsFor(LevelRole role)
        {
            var steps = new Mock<IUnitRefreshSteps>();
            steps.SetupGet(x => x.Role).Returns(role);
            return steps;
        }

        private static Team TeamUpdated(DateTime updateTime, int id) => new() { Id = id, Name = $"Team {id}", UpdateTime = updateTime };

        private static Portfolio PortfolioUpdated(DateTime updateTime, int id) => new() { Id = id, Name = $"Portfolio {id}", UpdateTime = updateTime };

        private async Task AdvanceTimeUntil(Func<bool> condition)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!condition())
            {
                Assert.That(DateTime.UtcNow, Is.LessThan(deadline), "The condition did not hold within 10 seconds of moving the fake clock on.");
                time.Advance(TimeSpan.FromMinutes(1));
                await Task.Delay(5);
            }
        }

        private static async Task WaitUntilVerified(Action verification)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (true)
            {
                try
                {
                    verification();
                    return;
                }
                catch (MockException) when (DateTime.UtcNow < deadline)
                {
                    await Task.Delay(10);
                }
            }
        }
    }
}
