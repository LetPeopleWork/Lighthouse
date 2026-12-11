using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Tests.Services.Implementation
{
    [TestFixture]
    public class BlackoutDaysExtensionsTest
    {
        [Test]
        public void GetBlackoutDayIndices_NoBlackoutPeriods_ReturnsEmpty()
        {
            var result = Array.Empty<BlackoutPeriod>().GetBlackoutDayIndices(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetBlackoutDayIndices_BlackoutFullyWithinRange_ReturnsCorrectIndices()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 3), new DateOnly(2025, 1, 5), string.Empty)
            };

            var result = blackoutPeriods.GetBlackoutDayIndices(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.EquivalentTo([2, 3, 4]));
        }

        [Test]
        public void GetBlackoutDayIndices_BlackoutPartiallyOverlapsStart_ClampsToRange()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2024, 12, 29), new DateOnly(2025, 1, 2), string.Empty)
            };

            var result = blackoutPeriods.GetBlackoutDayIndices(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.EquivalentTo([0, 1]));
        }

        [Test]
        public void GetBlackoutDayIndices_BlackoutPartiallyOverlapsEnd_ClampsToRange()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 9), new DateOnly(2025, 1, 15), string.Empty)
            };

            var result = blackoutPeriods.GetBlackoutDayIndices(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.EquivalentTo([8, 9]));
        }

        [Test]
        public void GetBlackoutDayIndices_BlackoutOutsideRange_ReturnsEmpty()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 2, 1), new DateOnly(2025, 2, 5), string.Empty)
            };

            var result = blackoutPeriods.GetBlackoutDayIndices(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetBlackoutDayIndices_MultipleBlackoutPeriods_ReturnsCombinedIndices()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 2), new DateOnly(2025, 1, 3), string.Empty),
                new BlackoutPeriod(new DateOnly(2025, 1, 7), new DateOnly(2025, 1, 8), string.Empty)
            };

            var result = blackoutPeriods.GetBlackoutDayIndices(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.EquivalentTo([1, 2, 6, 7]));
        }

        [Test]
        public void IsBlackoutDay_DateOnly_WithinBlackoutPeriod_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 3), new DateOnly(2025, 1, 5), string.Empty)
            };

            Assert.That(blackoutPeriods.IsBlackoutDay(new DateOnly(2025, 1, 4)), Is.True);
        }

        [Test]
        public void IsBlackoutDay_DateOnly_OutsideBlackoutPeriod_ReturnsFalse()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 3), new DateOnly(2025, 1, 5), string.Empty)
            };

            Assert.That(blackoutPeriods.IsBlackoutDay(new DateOnly(2025, 1, 6)), Is.False);
        }

        [Test]
        public void IsBlackoutDay_DateOnly_OnBoundary_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 3), new DateOnly(2025, 1, 5), string.Empty)
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(blackoutPeriods.IsBlackoutDay(new DateOnly(2025, 1, 3)), Is.True);
                Assert.That(blackoutPeriods.IsBlackoutDay(new DateOnly(2025, 1, 5)), Is.True);
            }
        }

        [Test]
        public void IsBlackoutDay_DateTime_WithinBlackoutPeriod_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 3), new DateOnly(2025, 1, 5), string.Empty)
            };

            Assert.That(blackoutPeriods.IsBlackoutDay(new DateTime(2025, 1, 4, 14, 30, 0, DateTimeKind.Utc)), Is.True);
        }

        [Test]
        public void IsBlackoutDay_NoBlackoutPeriods_ReturnsFalse()
        {
            Assert.That(Array.Empty<BlackoutPeriod>().IsBlackoutDay(new DateOnly(2025, 1, 4)), Is.False);
        }

        [Test]
        public void HasOverlapWithDateRange_NoBlackoutPeriods_ReturnsFalse()
        {
            var result = Array.Empty<BlackoutPeriod>().HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.False);
        }

        [Test]
        public void HasOverlapWithDateRange_BlackoutFullyWithinRange_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 15), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.True);
        }

        [Test]
        public void HasOverlapWithDateRange_BlackoutPartiallyOverlapsStart_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2024, 12, 28), new DateOnly(2025, 1, 3), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.True);
        }

        [Test]
        public void HasOverlapWithDateRange_BlackoutPartiallyOverlapsEnd_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 28), new DateOnly(2025, 2, 5), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.True);
        }

        [Test]
        public void HasOverlapWithDateRange_BlackoutOutsideRange_ReturnsFalse()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 3, 1), new DateOnly(2025, 3, 10), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.False);
        }

        [Test]
        public void HasOverlapWithDateRange_BlackoutOnBoundaryDay_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 30), new DateOnly(2025, 1, 30), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.True);
        }

        [Test]
        public void HasOverlapWithDateRange_BlackoutEndsOnFirstDayOfRange_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2024, 12, 25), new DateOnly(2025, 1, 1), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.True);
        }

        private static ProcessBehaviourChart ChartWithPointsOn(params string[] days)
        {
            return new ProcessBehaviourChart
            {
                DataPoints = [.. days.Select(day => new ProcessBehaviourChartDataPoint(day, 1.0, [], []))],
            };
        }

        [Test]
        public void AnnotateBlackoutDays_ChartWithoutDataPoints_ReturnsTheSameChart()
        {
            var chart = new ProcessBehaviourChart();
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 5), string.Empty)
            };

            Assert.That(blackoutPeriods.AnnotateBlackoutDays(chart), Is.SameAs(chart));
        }

        [Test]
        public void AnnotateBlackoutDays_NoBlackoutPeriods_ReturnsTheSameChart()
        {
            var chart = ChartWithPointsOn("2025-01-02");

            Assert.That(Array.Empty<BlackoutPeriod>().AnnotateBlackoutDays(chart), Is.SameAs(chart));
        }

        [Test]
        public void AnnotateBlackoutDays_MarksOnlyThePointsFallingInABlackout()
        {
            var chart = ChartWithPointsOn("2025-01-01", "2025-01-02", "2025-01-03");
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 1, 2), new DateOnly(2025, 1, 2), string.Empty)
            };

            var result = blackoutPeriods.AnnotateBlackoutDays(chart);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.DataPoints[0].IsBlackout, Is.False);
                Assert.That(result.DataPoints[1].IsBlackout, Is.True);
                Assert.That(result.DataPoints[2].IsBlackout, Is.False);
            }
        }

        [Test]
        public void HasOverlapWithDateRange_MultiplePeriodsOneOverlaps_ReturnsTrue()
        {
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(new DateOnly(2025, 3, 1), new DateOnly(2025, 3, 5), string.Empty),
                new BlackoutPeriod(new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 12), string.Empty)
            };

            var result = blackoutPeriods.HasOverlapWithDateRange(
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 30, 0, 0, 0, DateTimeKind.Utc));

            Assert.That(result, Is.True);
        }

        private static readonly DateTime ProjectionStart = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static List<BlackoutPeriod> BlackoutPeriods(params (int StartOffset, int EndOffset)[] dayOffsets)
        {
            return dayOffsets
                .Select(offset => new BlackoutPeriod(DateOnly.FromDateTime(ProjectionStart.AddDays(offset.StartOffset)), DateOnly.FromDateTime(ProjectionStart.AddDays(offset.EndOffset)), string.Empty))
                .ToList();
        }

        [TestCase(3, 4, 12, TestName = "ProjectWorkingDays_TwoBlackoutDaysWithinSpan_PushesLandingByBlackoutCount")]
        [TestCase(10, 10, 11, TestName = "ProjectWorkingDays_BlackoutDayLandsOnNaiveTarget_RollsForwardIntrinsically")]
        [TestCase(10, 13, 14, TestName = "ProjectWorkingDays_ConsecutiveBlackoutSpan_RollsPastWholeSpan")]
        public void ProjectWorkingDays_SkipsBlackoutDays_LandsOnNthWorkingDay(int blackoutStartOffset, int blackoutEndOffset, int expectedDayOffset)
        {
            var blackoutPeriods = BlackoutPeriods((blackoutStartOffset, blackoutEndOffset));

            var result = blackoutPeriods.ProjectWorkingDays(ProjectionStart, 10);

            Assert.That(result, Is.EqualTo(ProjectionStart.AddDays(expectedDayOffset)));
        }

        [Test]
        public void ProjectWorkingDays_NoBlackoutPeriods_IsByteIdenticalToAddDays()
        {
            var result = Array.Empty<BlackoutPeriod>().ProjectWorkingDays(ProjectionStart, 10);

            Assert.That(result, Is.EqualTo(ProjectionStart.AddDays(10)));
        }

        [Test]
        public void ProjectWorkingDays_ZeroWorkingDays_ReturnsStart()
        {
            var blackoutPeriods = BlackoutPeriods((3, 4));

            var result = blackoutPeriods.ProjectWorkingDays(ProjectionStart, 0);

            Assert.That(result, Is.EqualTo(ProjectionStart));
        }

        [Test]
        public void CountWorkingDays_TwoBlackoutDaysWithinSpan_ExcludesThemFromCount()
        {
            var blackoutPeriods = BlackoutPeriods((3, 4));

            var result = blackoutPeriods.CountWorkingDays(ProjectionStart, ProjectionStart.AddDays(12));

            Assert.That(result, Is.EqualTo(10));
        }

        [Test]
        public void CountWorkingDays_NoBlackoutPeriods_IsByteIdenticalToCalendarDiff()
        {
            var result = Array.Empty<BlackoutPeriod>().CountWorkingDays(ProjectionStart, ProjectionStart.AddDays(12));

            Assert.That(result, Is.EqualTo(12));
        }

        [Test]
        public void CountWorkingDays_PastTarget_ReturnsNegativeUnclamped()
        {
            var blackoutPeriods = BlackoutPeriods((3, 4));

            var result = blackoutPeriods.CountWorkingDays(ProjectionStart, ProjectionStart.AddDays(-3));

            Assert.That(result, Is.EqualTo(-3));
        }

        [Test]
        public void CountWorkingDays_TargetEqualsStart_ReturnsZero()
        {
            var result = Array.Empty<BlackoutPeriod>().CountWorkingDays(ProjectionStart, ProjectionStart);

            Assert.That(result, Is.Zero);
        }

        [Test]
        public void CountWorkingDays_StartDayItselfIsBlackout_DoesNotCountTheStartDay()
        {
            var blackoutPeriods = BlackoutPeriods((0, 0));

            var result = blackoutPeriods.CountWorkingDays(ProjectionStart, ProjectionStart.AddDays(10));

            Assert.That(result, Is.EqualTo(10));
        }
    }
}
