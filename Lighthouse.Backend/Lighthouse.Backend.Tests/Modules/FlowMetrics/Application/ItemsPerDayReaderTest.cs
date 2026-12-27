using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    public class ItemsPerDayReaderTest
    {
        private static readonly int[] BothItems = [5, 6];

        private static readonly int[][] ItemsOfTheTwoDays = [[5, 6], [5]];

        [Test]
        public void An_item_open_on_two_days_is_listed_once_and_counts_on_each_day()
        {
            var from = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
            var to = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc);
            var leafUnit = new Team { Id = 1 };
            var longRunning = new WorkItem { Id = 5 };
            var unitMetrics = new Mock<IUnitMetrics>();
            unitMetrics.Setup(metrics => metrics.WorkInProgressOverTime(leafUnit, from, to))
                .Returns(new RunChartData(new Dictionary<int, List<WorkItemBase>> { [1] = [longRunning], [0] = [longRunning, new WorkItem { Id = 6 }] }));
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 3, 30, 9, 0, 0, TimeSpan.Zero));
            var reader = new ItemsPerDayReader(Mock.Of<IThroughputViewQuery>(), Mock.Of<IUnitThroughput>(), unitMetrics.Object, Mock.Of<IChartBlackoutDays>(), new FlowItemReader(Mock.Of<IBlockedItemService>(), clock));

            var itemsPerDay = reader.InProgress(leafUnit.OnAConnectionWithoutDefaults(), from, to);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(itemsPerDay.Items.Select(item => item.Id), Is.EquivalentTo(BothItems));
                Assert.That(itemsPerDay.IdsPerDay, Is.EqualTo(ItemsOfTheTwoDays));
                Assert.That(itemsPerDay.Total, Is.EqualTo(3));
            }
        }
    }
}
