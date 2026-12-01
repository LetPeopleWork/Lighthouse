using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class WithinSleAnswersCarryTheMinimumTest
    {
        [Test]
        public void TheWidgetAnswer_SaysHowManyClosedWorkItemsAShareNeeds()
        {
            var teamMetrics = new Mock<ITeamMetricsService>();
            teamMetrics
                .Setup(metrics => metrics.GetCycleTimeDataForTeam(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .Returns([]);
            var query = new WithinSleInfoQuery(
                teamMetrics.Object,
                Mock.Of<IPortfolioMetricsService>(),
                new FakeLighthouseClock(new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero)));

            var answer = query.GetForTeam(new Team { Id = 1, Name = "Team" }, new DateTime(2026, 11, 1), new DateTime(2026, 11, 27));

            Assert.That(answer.MinimumClosed, Is.EqualTo(5));
        }

        [Test]
        public void TheChartAnswer_SaysHowManyClosedWorkItemsADayNeeds()
        {
            var query = new WithinSleOverTimeSeriesQuery(
                Mock.Of<IWithinSleSnapshotRepository>(snapshots =>
                    snapshots.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()) == new List<WithinSleSnapshot>()),
                Mock.Of<IUnitReader>());

            var answer = query.GetSeries(1, OwnerType.Team, 30, null, null);

            Assert.That(answer.MinimumClosed, Is.EqualTo(5));
        }

        [Test]
        public void TheChartAnswer_NamesTheSleOfTheTeamForATeamAndOfThePortfolioForAPortfolioWithTheSameNumber()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(7)).Returns(new Team { Id = 7, Name = "Team", ServiceLevelExpectationProbability = 85, ServiceLevelExpectationRange = 10 });
            units.Setup(reader => reader.FindPortfolio(7)).Returns(new Portfolio { Id = 7, Name = "Portfolio", ServiceLevelExpectationProbability = 70, ServiceLevelExpectationRange = 30 });
            var query = new WithinSleOverTimeSeriesQuery(
                Mock.Of<IWithinSleSnapshotRepository>(snapshots =>
                    snapshots.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()) == new List<WithinSleSnapshot>()),
                units.Object);

            var team = query.GetSeries(7, OwnerType.Team, 30, null, null);
            var portfolio = query.GetSeries(7, OwnerType.Portfolio, 30, null, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((team.CurrentSlePercentile, team.CurrentSleDays), Is.EqualTo((85, 10)));
                Assert.That((portfolio.CurrentSlePercentile, portfolio.CurrentSleDays), Is.EqualTo((70, 30)));
            }
        }
    }
}
