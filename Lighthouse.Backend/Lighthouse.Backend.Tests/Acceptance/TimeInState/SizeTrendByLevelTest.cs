using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    [TestFixture(UnitLevel.Leaf)]
    [TestFixture(UnitLevel.Upper)]
    public class SizeTrendByLevelTest(UnitLevel level)
    {
        private static readonly DateTime InThePeriodBefore = TimedUnit.Day(-100);
        private static readonly DateTime InTheDates = TimedUnit.Day(40);

        private TimedUnit unit = null!;

        [SetUp]
        public void SetUp() => unit = new TimedUnit(level);

        [TearDown]
        public void TearDown() => unit.Dispose();

        [Test]
        public void With_features_in_both_periods_the_widget_claims_the_change()
        {
            unit.ClosedFeatureOfSize("BEFORE", InThePeriodBefore, size: 3);
            unit.ClosedFeatureOfSize("NOW", InTheDates, size: 8);

            Assert.That(unit.SizePercentilesInfo().Comparison.Direction, Is.EqualTo("up"));
        }

        [Test]
        public void With_nothing_in_the_period_before_the_rows_show_it_as_absent_and_no_trend_is_claimed()
        {
            unit.ClosedFeatureOfSize("NOW", InTheDates, size: 8);

            var comparison = unit.SizePercentilesInfo().Comparison;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(comparison.Direction, Is.EqualTo("none"));
                Assert.That(comparison.CurrentLabel, Is.EqualTo("2026-06-01 \u2013 2026-11-30"));
                Assert.That(comparison.PreviousLabel, Is.EqualTo("2025-11-30 \u2013 2026-05-31"));
                Assert.That(comparison.DetailRows!.Select(row => row.PreviousValue), Is.All.EqualTo("\u2013"));
            }
        }

        [Test]
        public void With_nothing_in_the_current_period_the_widget_claims_no_change()
        {
            unit.ClosedFeatureOfSize("BEFORE", InThePeriodBefore, size: 3);

            var widget = unit.SizePercentilesInfo();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(widget.Percentiles, Is.Empty);
                Assert.That(
                    widget.Comparison,
                    Is.EqualTo(new InfoWidgetComparisonDto("none", "Feature Size Percentiles", null, null, null, null, null, null)));
            }
        }
    }
}
