using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Background
{
    public class UnitUpdaterTest
    {
        private static readonly string[] WhatAScheduledCheckLogs =
        [
            "Start Executing the refresh loop",
            "Checked every unit - next check in 01:00:00",
            "Stopping the refresh loop",
        ];

        private static readonly int[] TheTeamThenLevelTwoThenLevelThree = [1, 3, 8];

        private readonly FakeTimeProvider time = new(new DateTimeOffset(2025, 3, 14, 9, 30, 0, TimeSpan.Zero));

        private Mock<IUnitRefreshSteps> leafSteps;
        private Mock<IUnitRefreshSteps> featureLevelSteps;
        private Mock<TeamRepository> teams;
        private Mock<PortfolioRepository> portfolios;
        private Mock<IServiceScopeFactory> scopeFactory;
        private Mock<IDataFreshnessPolicy> freshness;
        private Mock<IOrganisationStructureQuery> structureQuery;
        private Mock<ILogger<UnitUpdater>> logger;

        private DateTime Now => time.GetUtcNow().UtcDateTime;

        [SetUp]
        public void SetUp()
        {
            logger = new Mock<ILogger<UnitUpdater>>();
            leafSteps = StepsFor(LevelRole.Leaf);
            featureLevelSteps = StepsFor(LevelRole.FeatureLevel);
            teams = UnitRepositoryDoubles.Teams();
            teams.Setup(x => x.GetAll()).Returns([]);
            portfolios = UnitRepositoryDoubles.Portfolios();
            portfolios.Setup(x => x.GetAll()).Returns([]);

            freshness = new Mock<IDataFreshnessPolicy>();
            freshness.Setup(x => x.IsDue(It.IsAny<UnitId>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
            freshness.Setup(x => x.UntilTheNextCheck(It.IsAny<CancellationToken>())).ReturnsAsync(TimeSpan.FromMinutes(60));

            structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(x => x.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.NotMigrated());

            var services = new Mock<IServiceProvider>();
            services.Setup(x => x.GetService(typeof(IOrganisationStructureQuery))).Returns(structureQuery.Object);
            services.Setup(x => x.GetService(typeof(IUnitReader))).Returns(new UnitReader(teams.Object, portfolios.Object, structureQuery.Object));
            services.Setup(x => x.GetService(typeof(IDataFreshnessPolicy))).Returns(freshness.Object);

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
        public async Task Schedule_RefreshesTheUnitsTheirLevelsValueMakesDue_AtTheirOwnAge()
        {
            var dueTeam = TeamUpdated(Now.AddMinutes(-180), id: 1);
            var freshTeam = TeamUpdated(Now.AddMinutes(-30), id: 2);
            var duePortfolio = PortfolioUpdated(Now.AddMinutes(-120), id: 3);
            teams.Setup(x => x.GetAll()).Returns([dueTeam, freshTeam]);
            portfolios.Setup(x => x.GetAll()).Returns([duePortfolio]);
            freshness.Setup(x => x.IsDue(UnitId.ForTeam(1), 180, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            freshness.Setup(x => x.IsDue(UnitId.ForPortfolio(3), 120, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() =>
            {
                leafSteps.Verify(x => x.TriggerUpdate(dueTeam.Id), Times.Once);
                featureLevelSteps.Verify(x => x.TriggerUpdate(duePortfolio.Id), Times.Once);
            });
            await Eventually.Holds(() => Logged(LogLevel.Information).Contains(WhatAScheduledCheckLogs[1]), "The scheduled check never logged its second line.");
            await subject.StopAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                leafSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Once);
                featureLevelSteps.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Once);
                Assert.That(Logged(LogLevel.Information), Is.SupersetOf(WhatAScheduledCheckLogs));
                Assert.That(Logged(LogLevel.Debug), Is.EquivalentTo(new[]
                {
                    $"The data of {UnitId.ForTeam(1)} is 180 minutes old - requesting its refresh",
                    $"The data of {UnitId.ForPortfolio(3)} is 120 minutes old - requesting its refresh",
                }));
            }
        }

        [Test]
        public async Task Schedule_DueUnits_AreRequestedLevelByLevelFromTheLeafUp()
        {
            var onTheTopLevel = PortfolioUpdated(Now.AddMinutes(-120), id: 8);
            onTheTopLevel.PlaceOnUpperLevel(LevelId.FromNumber(3));
            portfolios.Setup(x => x.GetAll()).Returns([onTheTopLevel, PortfolioUpdated(Now.AddMinutes(-120), id: 3)]);
            teams.Setup(x => x.GetAll()).Returns([TeamUpdated(Now.AddMinutes(-120), id: 1)]);
            freshness.Setup(x => x.IsDue(It.IsAny<UnitId>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            structureQuery.Setup(x => x.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView(
            [
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Task", "Tasks"),
                new LevelView(LevelId.Portfolio, 2, "Portfolio", "Portfolios", "Feature", "Features"),
                new LevelView(LevelId.FromNumber(3), 3, "Program", "Programs", "Epic", "Epics"),
            ])));
            var requested = new List<int>();
            leafSteps.Setup(x => x.TriggerUpdate(It.IsAny<int>())).Callback<int>(requested.Add);
            featureLevelSteps.Setup(x => x.TriggerUpdate(It.IsAny<int>())).Callback<int>(requested.Add);
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() => freshness.Verify(x => x.UntilTheNextCheck(It.IsAny<CancellationToken>()), Times.Once));
            await subject.StopAsync(CancellationToken.None);

            Assert.That(requested, Is.EqualTo(TheTeamThenLevelTwoThenLevelThree));
        }

        [Test]
        public async Task Schedule_ACheckThatFails_IsLoggedAndTheNextCheckStillRuns()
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
                Assert.That(Logged(LogLevel.Information), Does.Contain("Stopping the refresh loop"));
            }
        }

        [Test]
        public async Task Schedule_ACheckThatFails_IsNotTriedAgainForFiveMinutes()
        {
            teams.Setup(x => x.GetAll()).Throws(new InvalidOperationException("the database is away"));
            var subject = CreateSubject(leafSteps, featureLevelSteps);

            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() => teams.Verify(x => x.GetAll(), Times.AtLeastOnce));
            var firstAttempt = time.GetUtcNow();
            await AdvanceTimeUntil(() => teams.Invocations.Count(i => i.Method.Name == nameof(IRepository<Team>.GetAll)) >= 2);
            var secondAttempt = time.GetUtcNow();
            await subject.StopAsync(CancellationToken.None);

            Assert.That(secondAttempt - firstAttempt, Is.GreaterThanOrEqualTo(TimeSpan.FromMinutes(5)));
        }

        [Test]
        public async Task Schedule_AWakeUp_ChecksEveryUnitAtOnceWithoutWaitingForTheNextCheck()
        {
            var wakeUp = new RefreshLoopWakeUp();
            var subject = CreateSubject(wakeUp, leafSteps, featureLevelSteps);
            await subject.StartAsync(CancellationToken.None);
            await WaitUntilVerified(() => freshness.Verify(x => x.UntilTheNextCheck(It.IsAny<CancellationToken>()), Times.Once));

            wakeUp.Release();

            await WaitUntilVerified(() => freshness.Verify(x => x.UntilTheNextCheck(It.IsAny<CancellationToken>()), Times.Exactly(2)));
            await subject.StopAsync(CancellationToken.None);
        }

        private UnitUpdater CreateSubject(params Mock<IUnitRefreshSteps>[] steps) => CreateSubject(new RefreshLoopWakeUp(), steps);

        private UnitUpdater CreateSubject(RefreshLoopWakeUp wakeUp, params Mock<IUnitRefreshSteps>[] steps)
            => new([.. steps.Select(step => step.Object)], scopeFactory.Object, wakeUp, time, logger.Object, NoStartDelay);

        private static readonly RefreshStartDelay NoStartDelay = new(TimeSpan.Zero);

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
