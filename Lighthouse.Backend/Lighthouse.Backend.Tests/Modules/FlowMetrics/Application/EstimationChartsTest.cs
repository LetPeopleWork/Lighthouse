using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using static Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.ChartTestData;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class EstimationChartsTest
    {
        [Test]
        public void The_estimation_charts_place_each_estimate_on_its_own_item()
        {
            var unit = new Team { Id = 1, Name = "Leaf unit", WorkTrackingSystemConnectionId = 7 };
            unit.OwnEstimation(new EstimationBundle(5, "points", false, []));
            var paired = new TeamOnItsConnection(unit, new WorkTrackingSystemConnection { Id = 7 });
            List<WorkItemBase> items =
            [
                Estimated("3", Item(1, started: Utc(27, 21, 59), closed: Utc(27, 22, 1))),
                Estimated("3", Item(2, started: Utc(20, 9, 0), closed: Utc(21, 9, 0))),
                Estimated("8", Item(3, started: Utc(1, 9, 0), closed: Utc(5, 9, 0))),
                Estimated("large", Item(4, started: Utc(1, 9, 0), closed: Utc(5, 9, 0))),
            ];

            var againstCycleTime = new EstimationCharts(FirstOfAugust).BuildEstimationVsCycleTimeResponse(paired, items);
            var sizes = EstimationCharts.BuildFeatureSizeEstimationResponse(paired, items);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(againstCycleTime.DataPoints.Select(point => $"{string.Join(',', point.WorkItemIds)}|{point.EstimationNumericValue}|{point.EstimationDisplayValue}|{point.CycleTime}"),
                    Is.EquivalentTo(new List<string> { "1,2|3|3|2", "3|8|8|5" }));
                Assert.That(againstCycleTime.Diagnostics, Is.EqualTo(new EstimationVsCycleTimeDiagnostics(4, 3, 0, 1)));
                Assert.That((againstCycleTime.Status, againstCycleTime.EstimationUnit), Is.EqualTo((EstimationVsCycleTimeStatus.Ready, "points")));
                Assert.That(sizes.FeatureEstimations.Select(point => (point.FeatureId, point.EstimationNumericValue, point.EstimationDisplayValue)),
                    Is.EqualTo(new List<(int, double, string)> { (1, 3, "3"), (2, 3, "3"), (3, 8, "8") }));
            }
        }

        [Test]
        public void Without_an_estimation_field_both_estimation_charts_say_so_and_count_nothing()
        {
            var unit = Paired(new EstimationBundle(null, "points", false, []));
            List<WorkItemBase> items = [Estimated("3", Item(1, started: Utc(20, 9, 0), closed: Utc(21, 9, 0)))];

            var againstCycleTime = new EstimationCharts(FirstOfAugust).BuildEstimationVsCycleTimeResponse(unit, items);
            var sizes = EstimationCharts.BuildFeatureSizeEstimationResponse(unit, items);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((againstCycleTime.Status, sizes.Status), Is.EqualTo((EstimationVsCycleTimeStatus.NotConfigured, EstimationVsCycleTimeStatus.NotConfigured)));
                Assert.That(againstCycleTime.Diagnostics, Is.EqualTo(new EstimationVsCycleTimeDiagnostics(0, 0, 0, 0)));
                Assert.That(againstCycleTime.DataPoints, Is.Empty);
                Assert.That(sizes.FeatureEstimations, Is.Empty);
            }
        }

        [TestCase(null, 0, TestName = "Both_estimation_charts_have_no_data_without_an_item")]
        [TestCase("large", 1, TestName = "Both_estimation_charts_have_no_data_when_no_estimate_can_be_read")]
        public void Both_estimation_charts_have_no_data(string? estimate, int items)
        {
            var unit = Paired(new EstimationBundle(5, "points", false, []));
            List<WorkItemBase> closed = estimate == null ? [] : [Estimated(estimate, Item(1, started: Utc(20, 9, 0), closed: Utc(21, 9, 0)))];

            var againstCycleTime = new EstimationCharts(FirstOfAugust).BuildEstimationVsCycleTimeResponse(unit, closed);
            var sizes = EstimationCharts.BuildFeatureSizeEstimationResponse(unit, closed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((againstCycleTime.Status, sizes.Status), Is.EqualTo((EstimationVsCycleTimeStatus.NoData, EstimationVsCycleTimeStatus.NoData)));
                Assert.That(againstCycleTime.Diagnostics, Is.EqualTo(new EstimationVsCycleTimeDiagnostics(items, 0, 0, items)));
                Assert.That(againstCycleTime.DataPoints, Is.Empty);
                Assert.That(sizes.FeatureEstimations, Is.Empty);
            }
        }

        [Test]
        public void Estimates_in_words_are_placed_by_their_position_among_the_values_of_the_unit()
        {
            var unit = Paired(new EstimationBundle(5, "shirts", true, ["S", "M", "L"]));
            List<WorkItemBase> items =
            [
                Estimated("m", Item(1, started: Utc(20, 9, 0), closed: Utc(21, 9, 0))),
                Estimated("XL", Item(2, started: Utc(20, 9, 0), closed: Utc(21, 9, 0))),
            ];

            var againstCycleTime = new EstimationCharts(FirstOfAugust).BuildEstimationVsCycleTimeResponse(unit, items);
            var sizes = EstimationCharts.BuildFeatureSizeEstimationResponse(unit, items);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(againstCycleTime.DataPoints.Select(point => $"{string.Join(',', point.WorkItemIds)}|{point.EstimationNumericValue}|{point.EstimationDisplayValue}"), Is.EqualTo(new List<string> { "1|1|M" }));
                Assert.That(sizes.FeatureEstimations.Select(point => (point.FeatureId, point.EstimationNumericValue, point.EstimationDisplayValue)), Is.EqualTo(new List<(int, double, string)> { (1, 1, "M") }));
                Assert.That(againstCycleTime.Diagnostics, Is.EqualTo(new EstimationVsCycleTimeDiagnostics(2, 1, 1, 0)));
                Assert.That((againstCycleTime.UseNonNumericEstimation, againstCycleTime.EstimationUnit), Is.EqualTo((true, "shirts")));
                Assert.That((sizes.UseNonNumericEstimation, sizes.EstimationUnit), Is.EqualTo((true, "shirts")));
                Assert.That(againstCycleTime.CategoryValues, Is.EqualTo(new List<string> { "S", "M", "L" }));
                Assert.That(sizes.CategoryValues, Is.EqualTo(new List<string> { "S", "M", "L" }));
            }
        }

        private static TeamOnItsConnection Paired(EstimationBundle estimation)
        {
            var unit = new Team { Id = 1, Name = "Leaf unit", WorkTrackingSystemConnectionId = 7 };
            unit.OwnEstimation(estimation);
            return new TeamOnItsConnection(unit, new WorkTrackingSystemConnection { Id = 7 });
        }

        private static WorkItem Estimated(string estimate, WorkItem item)
        {
            item.AdditionalFieldValues[5] = estimate;
            return item;
        }
    }
}
