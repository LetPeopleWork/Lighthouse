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

        private static WorkItem Estimated(string estimate, WorkItem item)
        {
            item.AdditionalFieldValues[5] = estimate;
            return item;
        }
    }
}
