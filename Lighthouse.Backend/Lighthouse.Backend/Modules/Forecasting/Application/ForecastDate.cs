using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>A percentile of a forecast read as a date.</summary>
    public sealed record ForecastDate(int Percentile, DateTime ExpectedDate, bool BeyondHorizon, int HorizonYears, bool FilterApplied, string? ExcludedSummary)
    {
        public static IReadOnlyList<int> UsualPercentiles { get; } = [50, 70, 85, 95];

        /// <param name="forecast">
        /// A completion distribution or a start one. Both are read the same way - a day off the
        /// histogram, projected over working days - which is why the day-to-date translation stays in one
        /// place. Only a completion carries the throughput-filter notice, so only a completion sets it.
        /// </param>
        public static ForecastDate Of(ForecastBase forecast, int percentile, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            var reading = forecast.GetPercentile(percentile);
            var completion = forecast as WhenForecast;

            return new ForecastDate(
                percentile,
                reading.ExpectedDateFrom(today, blackoutPeriods),
                reading.IsBeyondHorizon,
                ForecastHorizon.Years,
                completion?.FilterApplied ?? false,
                completion?.ExcludedSummary);
        }
    }
}
