using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Domain
{
    [TestFixture]
    public class PeriodComparisonTest
    {
        private static readonly DateTime CurrentStart = new(2026, 7, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime CurrentEnd = new(2026, 7, 29, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime PreviousStart = new(2026, 7, 24, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime PreviousEnd = new(2026, 7, 26, 0, 0, 0, DateTimeKind.Utc);

        private const string CurrentRange = "2026-07-27 – 2026-07-29";

        private const string PreviousRange = "2026-07-24 – 2026-07-26";

        [TestCase(0.86, 0.80, "up", "86%", "80%", "+6pp")]
        [TestCase(0.85, 0.80, "flat", "85%", "80%", "+5pp")]
        [TestCase(0.80, 0.80, "flat", "80%", "80%", "0pp")]
        [TestCase(0.75, 0.80, "flat", "75%", "80%", "-5pp")]
        [TestCase(0.74, 0.80, "down", "74%", "80%", "-6pp")]
        public void The_predictability_score_has_a_trend_only_above_five_points_of_difference(
            double current, double previous, string direction, string currentText, string previousText, string delta)
        {
            var info = PeriodComparison.BuildPredictabilityScoreInfoDto(
                new PeriodScore(current, HasThroughput: true), new PeriodScore(previous, HasThroughput: true),
                CurrentStart, CurrentEnd, PreviousStart, PreviousEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(info.Score, Is.EqualTo(current));
                Assert.That(info.Comparison, Is.EqualTo(new InfoWidgetComparisonDto(
                    direction, "Predictability Score", CurrentRange, currentText, PreviousRange, previousText, delta, null)));
            }
        }

        [Test]
        public void The_predictability_score_has_no_trend_when_the_previous_period_closed_nothing()
        {
            var info = PeriodComparison.BuildPredictabilityScoreInfoDto(
                new PeriodScore(0.8, HasThroughput: true), new PeriodScore(0, HasThroughput: false),
                CurrentStart, CurrentEnd, PreviousStart, PreviousEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(info.Score, Is.EqualTo(0.8));
                Assert.That(info.Comparison, Is.EqualTo(new InfoWidgetComparisonDto(
                    "none", "Predictability Score", CurrentRange, "80%", PreviousRange, "–", null, null)));
            }
        }

        [Test]
        public void The_predictability_score_has_no_comparison_when_the_current_period_closed_nothing()
        {
            var info = PeriodComparison.BuildPredictabilityScoreInfoDto(
                new PeriodScore(0, HasThroughput: false), new PeriodScore(0.8, HasThroughput: true),
                CurrentStart, CurrentEnd, PreviousStart, PreviousEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(info.Score, Is.Zero);
                Assert.That(info.Comparison, Is.EqualTo(new InfoWidgetComparisonDto(
                    "none", "Predictability Score", null, null, null, null, null, null)));
            }
        }

        [Test]
        public void Percentile_comparisons_are_labelled_and_dated_and_dash_a_percentile_the_previous_period_lacks()
        {
            List<PercentileValue> current = [new(50, 4), new(85, 9)];
            List<PercentileValue> previous = [new(50, 7)];

            var cycleTimes = PeriodComparison.BuildCycleTimePercentilesInfoDto(
                current, previous, CurrentStart, CurrentEnd, PreviousStart, PreviousEnd).Comparison;
            var sizes = PeriodComparison.BuildFeatureSizePercentilesInfoDto(
                current, previous, CurrentStart, CurrentEnd, PreviousStart, PreviousEnd).Comparison;

            using (Assert.EnterMultipleScope())
            {
                Assert.That((cycleTimes.MetricLabel, cycleTimes.CurrentLabel, cycleTimes.PreviousLabel),
                    Is.EqualTo(("Cycle Time Percentiles", CurrentRange, PreviousRange)));
                Assert.That(sizes.MetricLabel, Is.EqualTo("Feature Size Percentiles"));
                Assert.That(PeriodComparison.BuildFeatureSizePercentilesInfoDto(
                    previous, previous, CurrentStart, CurrentEnd, PreviousStart, PreviousEnd).Comparison.Direction, Is.EqualTo("flat"));
                Assert.That(cycleTimes.DetailRows, Is.EqualTo(new List<TrendDetailRowDto> { new("50th", "4", "7"), new("85th", "9", "–") }));
            }
        }
    }
}
