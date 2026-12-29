using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.API.DTO
{
    public class WhenForecastDto
    {
        public WhenForecastDto()
        {
        }

        public WhenForecastDto(ForecastBase forecast, int probability, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
            : this(ForecastDate.Of(forecast, probability, today, blackoutPeriods))
        {
        }

        public WhenForecastDto(ForecastDate date)
        {
            Probability = date.Percentile;
            BeyondHorizon = date.BeyondHorizon;
            HorizonYears = date.HorizonYears;
            ExpectedDate = date.ExpectedDate;
            FilterApplied = date.FilterApplied;
            ExcludedSummary = date.ExcludedSummary;
        }

        public int Probability { get; set; }

        public DateTime ExpectedDate { get; set; }

        public bool BeyondHorizon { get; set; }

        public int HorizonYears { get; set; }

        public bool FilterApplied { get; set; }

        public string? ExcludedSummary { get; set; }
    }
}
