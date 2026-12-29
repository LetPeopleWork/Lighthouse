using System.Diagnostics.CodeAnalysis;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// The period a backtest is scored on and the history it learns from. They exist only when they fit each other.
    /// </summary>
    public sealed record BacktestPeriods
    {
        private const int FewestDaysSinceTheStart = 14;

        private const int FewestDaysFromStartToEnd = 14;

        private BacktestPeriods(DateOnly start, DateOnly end, DateOnly historyStart, DateOnly historyEnd)
        {
            Start = start;
            End = end;
            HistoryStart = historyStart;
            HistoryEnd = historyEnd;
        }

        public DateOnly Start { get; }

        public DateOnly End { get; }

        public DateOnly HistoryStart { get; }

        public DateOnly HistoryEnd { get; }

        /// <param name="refusal">The first rule the days break. It says nothing when the periods are created.</param>
        public static bool TryCreate(
            DateOnly today,
            DateOnly start,
            DateOnly end,
            DateOnly historyStart,
            DateOnly historyEnd,
            [NotNullWhen(true)] out BacktestPeriods? periods,
            out BacktestRefusalReason refusal)
        {
            periods = null;
            refusal = default;

            if (start > today.AddDays(-FewestDaysSinceTheStart))
            {
                refusal = BacktestRefusalReason.StartTooRecent;
            }
            else if (end.DayNumber - start.DayNumber < FewestDaysFromStartToEnd)
            {
                refusal = BacktestRefusalReason.PeriodTooShort;
            }
            else if (historyEnd > start)
            {
                refusal = BacktestRefusalReason.HistoryEndsAfterStart;
            }
            else if (historyStart >= historyEnd)
            {
                refusal = BacktestRefusalReason.HistoryStartNotBeforeItsEnd;
            }
            else
            {
                periods = new BacktestPeriods(start, end, historyStart, historyEnd);
            }

            return periods is not null;
        }
    }
}
