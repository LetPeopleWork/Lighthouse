using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>Which of a Team's finished Work Items its forecasts draw from, and whether they are enough.</summary>
    [TestFixture]
    public class ForecastThroughputTest
    {
        private static readonly Team TheTeam = new() { Id = 7, Name = "Payments", ThroughputHistory = 30 };

        private Mock<ITeamMetricsService> teamMetrics = null!;

        [SetUp]
        public void GiveTheTestItsOwnMetrics() => teamMetrics = new Mock<ITeamMetricsService>();

        [TestCase(4, false)]
        [TestCase(5, true)]
        public void A_forecast_needs_five_days_on_which_the_Team_finished_something(int daysWithThroughput, bool isEnough)
        {
            GivenTheTeamFinished(daysWithThroughput, window: TheTeamsOwnWindow());

            Assert.That(Subject().StatusOf(TheTeam, ThroughputFilterMode.RespectTeamSetting).HasSufficientData, Is.EqualTo(isEnough));
        }

        [Test]
        public void The_window_handed_in_is_the_one_read()
        {
            var fixedWindow = new ThroughputSettings(new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 3, 9, 0, 0, 0, DateTimeKind.Utc), 9);
            var finished = GivenTheTeamFinished(3, fixedWindow);

            var status = Subject().StatusOf(TheTeam, _ => new ForecastWindow(fixedWindow, null), ThroughputFilterMode.RespectTeamSetting);

            Assert.That(status, Is.EqualTo(new ForecastThroughputStatus(finished, false, null, HasSufficientData: false)));
        }

        private static ThroughputSettings TheTeamsOwnWindow() => TheTeam.GetThroughputSettings(TestToday.Clock.Today);

        private Throughput GivenTheTeamFinished(int daysWithThroughput, ThroughputSettings window)
        {
            var finished = RunChartDataGenerator.GenerateThroughput([.. Enumerable.Repeat(1, daysWithThroughput), 0, 0]);
            teamMetrics
                .Setup(metrics => metrics.GetBlackoutAwareThroughputForTeam(TheTeam, window.StartDate, window.EndDate, ThroughputFilterMode.SkipFilter))
                .Returns(finished);

            return finished;
        }

        private ForecastThroughput Subject()
            => new(
                teamMetrics.Object,
                new ForecastFilterRuleService(new RuleEvaluator<WorkItem>(), new WorkItemFieldProvider(), Mock.Of<ILicenseService>(), LeafCapacityFromTheTeam.OfNoTeam),
                LeafCapacityFromTheTeam.OfTheTeams(new Dictionary<int, Team> { [TheTeam.Id] = TheTeam }),
                TestToday.Clock);
    }
}
