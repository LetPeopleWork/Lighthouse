using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class UnitSizeMetricsProcessBehaviourTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheUpperUnitABaseline()
        {
            world = new UnitWorld();
            world.BaselineFromFebruary(world.UpperUnit);
            world.AddUpperFeature(1, size: 2, StateCategories.Done, UnitWorld.At(2, 18));
            world.AddUpperFeature(2, size: 4, StateCategories.Done, UnitWorld.At(2, 24));
        }

        [TearDown]
        public void Forget() => world.Dispose();

        [Test]
        public void Each_point_stands_at_the_moment_its_item_was_closed()
        {
            world.AddUpperFeature(3, size: 6, StateCategories.Done, UnitWorld.At(3, 9, 23, 30));
            world.AddUpperFeature(4, size: 11, StateCategories.Done, UnitWorld.At(3, 4));

            var chart = ChartOfMarch();

            Assert.That(string.Join(", ", chart.DataPoints.Select(point => $"{point.XValue}={string.Join('+', point.WorkItemIds)}")), Is.EqualTo("2026-03-04T09:00:00Z=4, 2026-03-09T23:30:00Z=3"));
        }

        [Test]
        public void A_chart_without_points_says_that_nothing_closed_had_a_size()
        {
            world.AddUpperFeature(3, size: 0, StateCategories.Done, UnitWorld.At(3, 9));

            var chart = ChartOfMarch();

            Assert.That(chart.StatusReason, Is.EqualTo("No closed features with a non-zero size were found in the selected date range."));
        }

        private ProcessBehaviourChart ChartOfMarch()
            => world.Get<IUnitSizeMetrics>().ProcessBehaviour(world.UpperUnit, UnitWorld.At(3, 1), UnitWorld.At(3, 15));
    }
}
