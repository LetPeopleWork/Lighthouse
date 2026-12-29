
namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>What a forecast from the history would have said about the period, and what was finished in it.</summary>
    public sealed record Backtest(
        BacktestPeriods Periods,
        IReadOnlyList<ItemCountForecast> Percentiles,
        int ActualThroughput,
        bool FilterApplied,
        string? ExcludedSummary);
}
