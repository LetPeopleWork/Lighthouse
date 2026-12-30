using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class ReportChartCatalogTest
    {
        [TestCase("work-item-aging", true)]
        [TestCase("blocked-over-time", true)]
        [TestCase("cycle-time-scatterplot", false)]
        [TestCase("arrivals", false)]
        [TestCase("work-in-progress-over-time", false)]
        [TestCase("cumulative-flow", false)]
        public void Blocked_since_is_offered_only_where_the_items_are_read_as_blocked_today(string chart, bool isOffered)
        {
            Assert.That(ReportChartCatalog.ColumnsOf(chart, LevelRole.Leaf).Contains("blockedSince"), Is.EqualTo(isOffered));
        }
    }
}
