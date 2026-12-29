namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>Why the days asked for cannot be backtested.</summary>
    public enum BacktestRefusalReason
    {
        StartTooRecent,
        PeriodTooShort,
        HistoryEndsAfterStart,
        HistoryStartNotBeforeItsEnd,
    }
}
