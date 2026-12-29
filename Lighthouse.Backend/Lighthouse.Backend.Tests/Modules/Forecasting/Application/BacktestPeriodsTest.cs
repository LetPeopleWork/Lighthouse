using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>Days are written as their distance from today.</summary>
    [TestFixture]
    public class BacktestPeriodsTest
    {
        private static readonly DateOnly Today = new(2026, 3, 1);

        [TestCase(-14, 0, -44, -14)]
        [TestCase(-60, -46, -90, -60)]
        [TestCase(-60, -30, -61, -60)]
        public void Days_right_at_a_border_make_periods_that_keep_them(int start, int end, int historyStart, int historyEnd)
        {
            var created = TryCreate(start, end, historyStart, historyEnd, out var periods, out _);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created, Is.True);
                Assert.That(
                    (periods?.Start, periods?.End, periods?.HistoryStart, periods?.HistoryEnd),
                    Is.EqualTo((Day(start), Day(end), Day(historyStart), Day(historyEnd))));
            }
        }

        [TestCase(-13, 1, -43, -13, BacktestRefusalReason.StartTooRecent)]
        [TestCase(-60, -47, -90, -60, BacktestRefusalReason.PeriodTooShort)]
        [TestCase(-60, -30, -90, -59, BacktestRefusalReason.HistoryEndsAfterStart)]
        [TestCase(-60, -30, -60, -60, BacktestRefusalReason.HistoryStartNotBeforeItsEnd)]
        public void Days_one_past_a_border_are_refused(int start, int end, int historyStart, int historyEnd, BacktestRefusalReason expected)
        {
            var created = TryCreate(start, end, historyStart, historyEnd, out var periods, out var refusal);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created, Is.False);
                Assert.That(periods, Is.Null);
                Assert.That(refusal, Is.EqualTo(expected));
            }
        }

        [TestCase(-13, -12, 0, -1, BacktestRefusalReason.StartTooRecent)]
        [TestCase(-60, -59, -50, -55, BacktestRefusalReason.PeriodTooShort)]
        [TestCase(-60, -30, -50, -55, BacktestRefusalReason.HistoryEndsAfterStart)]
        public void Days_that_break_several_rules_are_refused_for_the_first_of_them(int start, int end, int historyStart, int historyEnd, BacktestRefusalReason expected)
        {
            TryCreate(start, end, historyStart, historyEnd, out _, out var refusal);

            Assert.That(refusal, Is.EqualTo(expected));
        }

        private static DateOnly Day(int fromToday) => Today.AddDays(fromToday);

        private static bool TryCreate(int start, int end, int historyStart, int historyEnd, out BacktestPeriods? periods, out BacktestRefusalReason refusal)
            => BacktestPeriods.TryCreate(Today, Day(start), Day(end), Day(historyStart), Day(historyEnd), out periods, out refusal);
    }
}
