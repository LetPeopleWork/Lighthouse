using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Application
{
    public class UpperUnitReportMetricSeriesTest
    {
        private const int SharedId = 7;

        private static readonly ReportWindow Window = new(new DateOnly(2026, 7, 5), new DateOnly(2026, 10, 2), 90);

        private static readonly DateTime FirstDay = new(2026, 7, 5, 0, 0, 0, DateTimeKind.Unspecified);

        private static readonly DateTime LastDay = new(2026, 10, 2, 0, 0, 0, DateTimeKind.Unspecified);

        private static readonly PercentileValue[] Percentiles = [new(50, 6), new(70, 11), new(85, 21), new(95, 30)];

        private static readonly int[] OneThenNoneInProgress = [1, 0];

        private static readonly int[] AgeOfTheTwoDays = [4, 9];

        private Mock<IUnitReader> units = null!;
        private Mock<IUnitMetrics> metrics = null!;
        private Mock<IUpperUnitItems> items = null!;
        private Portfolio portfolio = null!;
        private UpperUnitReportMetricSeries subject = null!;

        [SetUp]
        public void SetUp()
        {
            portfolio = new Portfolio { Name = "Apollo", Id = SharedId };
            units = new Mock<IUnitReader>();
            units.Setup(repository => repository.FindUpperUnit(SharedId)).Returns(portfolio);

            metrics = new Mock<IUnitMetrics>();
            items = new Mock<IUpperUnitItems>();
            metrics.Setup(service => service.CycleTimePercentiles(portfolio, FirstDay, LastDay)).Returns(Percentiles);
            items.Setup(service => service.ClosedBetween(portfolio, FirstDay, LastDay)).Returns([]);

            subject = new UpperUnitReportMetricSeries(units.Object, metrics.Object, Mock.Of<IUnitThroughput>(), items.Object, new FakeLighthouseClock(DateTimeOffset.UtcNow));
        }

        [Test]
        public void A_Portfolio_reads_its_own_series()
        {
            var percentiles = subject.CycleTimePercentiles(new ReportOwner(UnitId.ForPortfolio(SharedId)), Window);

            Assert.That(percentiles, Is.EqualTo(new CycleTimePercentiles(6, 11, 21, 30, 0)));
        }

        [Test]
        public void A_Portfolio_that_no_longer_exists_is_named_gone_by_kind_and_id()
        {
            var gone = new ReportOwner(UnitId.ForPortfolio(SharedId + 1));

            Assert.That(() => subject.CycleTimePercentiles(gone, Window),
                Throws.TypeOf<ReportOwnerGoneException>().With.Property(nameof(ReportOwnerGoneException.Owner)).EqualTo(gone));
        }

        [Test]
        public void Only_the_Features_with_a_Cycle_Time_count_as_finished()
        {
            var finished = new Feature { StateCategory = StateCategories.Done, StartedDate = new DateTime(2026, 8, 3, 9, 0, 0, DateTimeKind.Utc), ClosedDate = new DateTime(2026, 8, 5, 9, 0, 0, DateTimeKind.Utc) };
            var stillOpen = new Feature { StateCategory = StateCategories.Doing, StartedDate = new DateTime(2026, 8, 3, 9, 0, 0, DateTimeKind.Utc) };
            items.Setup(service => service.ClosedBetween(portfolio, FirstDay, LastDay)).Returns([finished, stillOpen]);

            var percentiles = subject.CycleTimePercentiles(new ReportOwner(UnitId.ForPortfolio(SharedId)), Window);

            Assert.That(percentiles.FinishedItems, Is.EqualTo(1));
        }

        [Test]
        public void The_daily_work_in_progress_and_total_age_are_those_of_the_upper_unit_over_the_window()
        {
            var upperUnit = new Portfolio { Id = SharedId };
            units.Setup(repository => repository.FindUpperUnit(SharedId)).Returns(upperUnit);
            metrics.Setup(service => service.WorkInProgressOverTime(upperUnit, FirstDay, LastDay)).Returns(new RunChartData(new Dictionary<int, List<WorkItemBase>> { [0] = [new Feature()], [1] = [] }));
            metrics.Setup(service => service.DailyTotalWorkItemAge(upperUnit, FirstDay, LastDay)).Returns([4, 9]);
            var owner = new ReportOwner(UnitId.ForPortfolio(SharedId));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.DailyWorkInProgress(owner, Window), Is.EqualTo(OneThenNoneInProgress));
                Assert.That(subject.DailyTotalWorkItemAge(owner, Window), Is.EqualTo(AgeOfTheTwoDays));
            }
        }

        [Test]
        public void A_leaf_unit_asking_the_upper_unit_series_is_told_what_it_asked_for_and_what_it_is()
        {
            Assert.That(() => subject.CycleTimePercentiles(new ReportOwner(UnitId.ForTeam(SharedId)), Window),
                Throws.ArgumentException.With.Message.StartWith("Only an upper unit's series can be read here, not the series of the leaf unit"));
        }

        [Test]
        public void A_Portfolio_with_no_finished_Features_reads_no_percentiles_and_no_finished_Features()
        {
            metrics.Setup(service => service.CycleTimePercentiles(portfolio, FirstDay, LastDay)).Returns([]);

            var percentiles = subject.CycleTimePercentiles(new ReportOwner(UnitId.ForPortfolio(SharedId)), Window);

            Assert.That(percentiles, Is.EqualTo(new CycleTimePercentiles(0, 0, 0, 0, 0)));
        }

        [Test]
        public void A_Team_never_reads_the_series_of_the_Portfolio_sharing_its_id()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => subject.CycleTimePercentiles(new ReportOwner(UnitId.ForTeam(SharedId)), Window), Throws.ArgumentException);
                units.Verify(repository => repository.FindUpperUnit(It.IsAny<int>()), Times.Never);
            }
        }
    }
}
