using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>The forecast window the metrics of a Team follow: the one held with its capacity, not a copy on the Team.</summary>
    [TestFixture]
    public class ForecastingAnswersToFlowMetricsTest
    {
        private static readonly Team TheTeam = new() { Id = 7, ThroughputHistory = 90 };

        [Test]
        public void A_window_that_moves_with_the_calendar_ends_on_the_day_asked_about()
        {
            var answers = AnswersFor(new LeafCapacityView(UnitId.ForTeam(TheTeam.Id), 1, false, 10, null, null, null));

            var days = answers.DaysOn(new DateOnly(2026, 3, 20), TheTeam);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((days.StartDate, days.EndDate), Is.EqualTo((new DateTime(2026, 3, 11), new DateTime(2026, 3, 20))));
                Assert.That(answers.RollingDaysOf(TheTeam), Is.EqualTo(10));
            }
        }

        [Test]
        public void A_window_with_fixed_dates_does_not_move_with_the_calendar()
        {
            var (start, end) = (new DateTime(2026, 1, 5), new DateTime(2026, 2, 6));
            var answers = AnswersFor(new LeafCapacityView(UnitId.ForTeam(TheTeam.Id), 1, true, 10, start, end, null));

            var days = answers.DaysOn(new DateOnly(2026, 3, 20), TheTeam);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((days.StartDate, days.EndDate), Is.EqualTo((start, end)));
                Assert.That(answers.RollingDaysOf(TheTeam), Is.Null);
            }
        }

        [Test]
        public void The_forecast_service_is_looked_up_once_however_many_questions_are_asked()
        {
            var provider = new Mock<IServiceProvider>();
            provider.Setup(services => services.GetService(typeof(IHowManySimulation))).Returns(Mock.Of<IHowManySimulation>());
            var answers = new ForecastingAnswersToFlowMetrics(provider.Object, Mock.Of<ILeafCapacityStore>());
            var throughput = new Throughput([[]]);

            answers.HowMany(throughput, 5);
            answers.HowMany(throughput, 5);

            provider.Verify(services => services.GetService(typeof(IHowManySimulation)), Times.Once);
        }

        private static ForecastingAnswersToFlowMetrics AnswersFor(LeafCapacityView capacity)
            => new(Mock.Of<IServiceProvider>(), Mock.Of<ILeafCapacityStore>(store => store.ForTeam(capacity.Team) == capacity));
    }
}
