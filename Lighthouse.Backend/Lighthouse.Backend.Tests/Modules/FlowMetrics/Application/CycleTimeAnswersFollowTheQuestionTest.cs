using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A remembered Cycle Time answer belongs to the dates and the definition it was asked with.
    /// </summary>
    [TestFixture]
    public class CycleTimeAnswersFollowTheQuestionTest
    {
        private LeafAndUpperUnit units = null!;

        [SetUp]
        public void GiveEachUnitItsItems() => units = new LeafAndUpperUnit();

        [TearDown]
        public void Forget() => units.Dispose();

        [TestCase(UnitLevel.Leaf, null, "2, 3, 4, 5, 8", "1, 10")]
        [TestCase(UnitLevel.Upper, null, "2, 3, 4, 5, 8", "1, 10")]
        [TestCase(UnitLevel.Leaf, LeafAndUpperUnit.BuildToReview, "3, 4, 5, 7, 8", "1, 2, 10")]
        [TestCase(UnitLevel.Upper, LeafAndUpperUnit.BuildToReview, "3, 4, 5, 7, 8", "1, 2, 10")]
        public void The_list_of_other_dates_holds_the_items_of_those_dates(UnitLevel level, int? definition, string inMarch, string inTheTwoWeeksBefore)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ListOf(level, units.FirstDay, units.LastDay, definition), Is.EqualTo(inMarch));
                Assert.That(ListOf(level, units.FirstDay.AddDays(-15), units.FirstDay.AddDays(-1), definition), Is.EqualTo(inTheTwoWeeksBefore));
            }
        }

        [Test]
        public void The_definition_zero_is_no_definition_so_the_comparison_is_that_of_the_default_Cycle_Time([Values] UnitLevel level)
        {
            var comparison = units.Metrics.CycleTimePercentilesComparison(units.On(level).Unit, units.FirstDay, units.LastDay, 0);

            Assert.That(string.Join(", ", comparison.Percentiles.Select(value => value.Value)), Is.EqualTo("3, 10, 15, 15"));
        }

        private string ListOf(UnitLevel level, DateTime from, DateTime to, int? definition)
        {
            var items = level == UnitLevel.Leaf
                ? units.LeafUnitMetrics.GetCycleTimeDataForTeam(units.LeafUnit, from, to, definition).Select(entry => entry.WorkItem.Id)
                : units.UpperUnitMetrics.GetNamedCycleTimeDataForPortfolio(units.UpperUnit, from, to, definition).Select(entry => entry.Feature.Id);

            return string.Join(", ", items.Order());
        }
    }
}
