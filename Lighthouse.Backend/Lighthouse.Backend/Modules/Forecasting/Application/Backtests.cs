using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// How a forecast for a leaf unit would have turned out over a past period, forecast over the period's days without
    /// the blackout days from what the unit finished in the history.
    /// </summary>
    public class Backtests(
        IUnitThroughput unitThroughput,
        IHowManySimulation howManySimulation,
        IBlackoutPeriodService blackoutPeriods,
        IForecastThroughput forecastThroughput)
    {
        public Backtest Of(Team leafUnit, BacktestPeriods periods, ThroughputFilterMode mode)
        {
            var history = unitThroughput.WithoutBlackoutDays(leafUnit, AsDateTime(periods.HistoryStart), AsDateTime(periods.HistoryEnd), mode);

            var start = AsDateTime(periods.Start);
            var end = AsDateTime(periods.End);
            var forecastDays = blackoutPeriods.GetEffectiveBlackoutDays(start, end).CountWorkingDays(start, end);
            var forecast = howManySimulation.HowMany(history, forecastDays);

            var finished = unitThroughput.Of(leafUnit, start, end, mode);
            var status = forecastThroughput.StatusOf(leafUnit, mode);

            return new Backtest(
                periods,
                [.. ForecastDate.UsualPercentiles.Select(percentile => ItemCountForecast.SoManyOrMore(forecast, percentile))],
                finished.Total,
                status.FilterApplied,
                status.ExcludedSummary);
        }

        private static DateTime AsDateTime(DateOnly day) => day.ToDateTime(TimeOnly.MinValue);
    }
}
