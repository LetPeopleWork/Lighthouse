using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The counts per day all have the same type, so a service that asks for the wrong one would still compile.
    /// </summary>
    [TestFixture]
    public class CountsPerDayComeFromTheOneImplementationTest
    {
        private static readonly DateTime FirstDay = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LastDay = new(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        private static readonly RunChartData Started = new();
        private static readonly RunChartData InProgress = new();

        [Test]
        public void A_leaf_unit_is_answered_its_started_items_and_its_work_in_progress()
        {
            var unit = new Team { Id = 1 };
            var service = new TeamMetricsService(NullLogger<TeamMetricsService>.Instance, MetricsOf(unit), null!, null!, null!, null!, null!, null!, TestToday.Clock);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(service.GetStartedItemsForTeam(unit, FirstDay, LastDay), Is.SameAs(Started));
                Assert.That(service.GetWorkInProgressOverTimeForTeam(unit, FirstDay, LastDay), Is.SameAs(InProgress));
            }
        }

        [Test]
        public void An_upper_unit_is_answered_its_started_items_its_arrivals_and_its_work_in_progress()
        {
            var unit = new Portfolio { Id = 1 };
            var service = new UpperUnitMetricsService(NullLogger<UpperUnitMetricsService>.Instance, MetricsOf(unit), null!, null!, null!, TestToday.Clock, null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(service.GetStartedItemsForPortfolio(unit, FirstDay, LastDay), Is.SameAs(Started));
                Assert.That(service.GetArrivalsForPortfolio(unit, FirstDay, LastDay), Is.SameAs(Started));
                Assert.That(service.GetFeaturesInProgressOverTimeForPortfolio(unit, FirstDay, LastDay), Is.SameAs(InProgress));
            }
        }

        private static IUnitMetrics MetricsOf(Unit unit)
        {
            var metrics = new Mock<IUnitMetrics>();
            metrics.Setup(asked => asked.StartedItems(unit, FirstDay, LastDay)).Returns(Started);
            metrics.Setup(asked => asked.WorkInProgressOverTime(unit, FirstDay, LastDay)).Returns(InProgress);

            return metrics.Object;
        }
    }
}
