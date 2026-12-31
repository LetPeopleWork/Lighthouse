using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class ReportChartCatalogTest
    {
        private const string OfEveryItem = "id,name,type,state,tags,parent,estimate,startedDate";

        [TestCase("throughput", LevelRole.Leaf, ",closedDate,cycleTime")]
        [TestCase("throughput", LevelRole.FeatureLevel, ",closedDate,cycleTime,size")]
        [TestCase("arrivals", LevelRole.Leaf, ",closedDate,cycleTime,workItemAge")]
        [TestCase("work-in-progress-over-time", LevelRole.Leaf, ",closedDate,cycleTime,workItemAge")]
        [TestCase("cumulative-flow", LevelRole.Leaf, ",closedDate,cycleTime,workItemAge")]
        [TestCase("work-item-aging", LevelRole.Leaf, ",workItemAge,sleRisk,blockedSince")]
        [TestCase("work-item-aging", LevelRole.FeatureLevel, ",workItemAge,blockedSince,size,forecasts")]
        [TestCase("blocked-over-time", LevelRole.Leaf, ",workItemAge,blockedSince")]
        [TestCase("blocked-over-time", LevelRole.FeatureLevel, ",workItemAge,blockedSince,size")]
        [TestCase("feature-size", LevelRole.Leaf, ",closedDate,cycleTime,workItemAge,size,forecasts")]
        public void A_list_can_have_the_columns_its_items_can_fill(string chart, LevelRole role, string ofTheseItems)
        {
            Assert.That(string.Join(",", ReportChartCatalog.ColumnsOf(chart, role)), Is.EqualTo(OfEveryItem + ofTheseItems));
        }

        [TestCase("throughput", "field:12", true)]
        [TestCase("throughput", "field:0", false)]
        [TestCase("predictability-score", "field:12", false)]
        public void An_additional_field_is_a_column_wherever_there_is_a_list(string chart, string column, bool isOffered)
        {
            Assert.That(ReportChartCatalog.Offers(chart, LevelRole.Leaf, column), Is.EqualTo(isOffered));
        }
    }
}
