using HotChocolate;
using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    [GraphQLName("Backtest")]
    public sealed record BacktestAnswer(
        DateOnly StartDate,
        DateOnly EndDate,
        DateOnly HistoricalStartDate,
        DateOnly HistoricalEndDate,
        IReadOnlyList<ItemCountForecastAnswer> Percentiles,
        int ActualThroughput,
        bool FilterApplied,
        string? ExcludedSummary)
    {
        public static BacktestAnswer Of(Backtest backtest) => new(
            backtest.Periods.Start,
            backtest.Periods.End,
            backtest.Periods.HistoryStart,
            backtest.Periods.HistoryEnd,
            ItemCountForecastAnswer.ListOf(backtest.Percentiles),
            backtest.ActualThroughput,
            backtest.FilterApplied,
            backtest.ExcludedSummary);
    }
}
