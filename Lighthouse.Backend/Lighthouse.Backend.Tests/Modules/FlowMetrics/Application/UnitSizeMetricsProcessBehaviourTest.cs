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

        [Test]
        public void Without_a_baseline_a_period_too_short_to_be_one_gives_no_points()
        {
            WithoutABaseline();
            world.AddUpperFeature(3, size: 6, StateCategories.Done, UnitWorld.At(3, 9));

            var chart = world.Get<IUnitSizeMetrics>().ProcessBehaviour(world.UpperUnit, UnitWorld.At(3, 1), UnitWorld.At(3, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That((chart.Status, chart.BaselineConfigured, chart.XAxisKind), Is.EqualTo((BaselineStatus.BaselineInvalid, false, XAxisKind.DateTime)));
                Assert.That(chart.DataPoints, Is.Empty);
            }
        }

        [TestCase(21)]
        [TestCase(22)]
        public void Without_a_baseline_the_period_asked_for_stands_in_for_one_even_when_it_ends_after_today(int lastDay)
        {
            WithoutABaseline();
            world.AddUpperFeature(3, size: 6, StateCategories.Done, UnitWorld.At(3, 9));
            world.AddUpperFeature(4, size: 11, StateCategories.Done, UnitWorld.At(3, 4));

            var chart = world.Get<IUnitSizeMetrics>().ProcessBehaviour(world.UpperUnit, UnitWorld.At(3, 1), UnitWorld.At(3, lastDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That((chart.Status, chart.BaselineConfigured, chart.XAxisKind), Is.EqualTo((BaselineStatus.Ready, false, XAxisKind.DateTime)));
                Assert.That(chart.DataPoints.Select(point => $"{point.YValue}"), Is.EqualTo(new List<string> { "11", "6" }));
            }
        }

        [Test]
        public void Items_closed_at_the_same_moment_are_judged_in_the_order_of_their_number()
        {
            world.AddUpperFeature(13, size: 9, StateCategories.Done, UnitWorld.At(2, 26));
            world.AddUpperFeature(12, size: 3, StateCategories.Done, UnitWorld.At(2, 26));
            world.AddUpperFeature(71, size: 7, StateCategories.Done, UnitWorld.At(3, 10));
            world.AddUpperFeature(70, size: 5, StateCategories.Done, UnitWorld.At(3, 10));

            var chart = ChartOfMarch();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart.DataPoints.Select(point => point.WorkItemIds.Single()), Is.EqualTo(new List<int> { 70, 71 }));
                Assert.That(chart.UpperNaturalProcessLimit, Is.EqualTo(12.48).Within(0.5), "The baseline is 2, 4, 3, 9 in this order.");
            }
        }

        [Test]
        public void An_item_without_a_size_does_not_count_towards_the_baseline()
        {
            world.AddUpperFeature(3, size: 0, StateCategories.Done, UnitWorld.At(2, 26));
            world.AddUpperFeature(4, size: 6, StateCategories.Done, UnitWorld.At(3, 9));

            var chart = ChartOfMarch();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart.Average, Is.EqualTo(3), "The baseline is the sizes 2 and 4.");
                Assert.That(chart.UpperNaturalProcessLimit, Is.EqualTo(8.32).Within(0.5));
            }
        }

        private void WithoutABaseline()
        {
            world.UpperUnit.ProcessBehaviourChartBaselineStartDate = null;
            world.UpperUnit.ProcessBehaviourChartBaselineEndDate = null;
        }

        private ProcessBehaviourChart ChartOfMarch()
            => world.Get<IUnitSizeMetrics>().ProcessBehaviour(world.UpperUnit, UnitWorld.At(3, 1), UnitWorld.At(3, 15));
    }
}
