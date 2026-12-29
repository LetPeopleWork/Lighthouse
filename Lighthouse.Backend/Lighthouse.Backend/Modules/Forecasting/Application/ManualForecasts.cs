using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// When a leaf unit will be done with a number of items, how many it will be done with by a day, and how likely it is
    /// to be done with that number by that day. Days are counted from the instance's today, without the blackout days.
    /// </summary>
    public class ManualForecasts(
        IForecastService forecastService,
        IHowManySimulation howManySimulation,
        IForecastThroughput forecastThroughput,
        IBlackoutPeriodService blackoutPeriods,
        ILighthouseClock clock)
    {
        public async Task<ManualForecast> Of(Team leafUnit, int? remainingItems, DateOnly? targetDay, ThroughputFilterMode mode)
        {
            var workingDaysToTarget = WorkingDaysUntil(targetDay);

            var dates = remainingItems is > 0
                ? await WhenDone(leafUnit, remainingItems.Value, workingDaysToTarget, mode)
                : ManualForecast.NothingAsked;

            return workingDaysToTarget > 0
                ? WithItemCounts(dates, leafUnit, workingDaysToTarget, mode)
                : dates;
        }

        private int WorkingDaysUntil(DateOnly? targetDay)
        {
            if (targetDay is null)
            {
                return 0;
            }

            var today = clock.TodayAsUtcMidnight;
            var target = InstanceCalendar.AsUtcMidnight(targetDay.Value);

            return blackoutPeriods.GetEffectiveBlackoutDays(today, target).CountWorkingDays(today, target);
        }

        private async Task<ManualForecast> WhenDone(Team leafUnit, int remainingItems, int workingDaysToTarget, ThroughputFilterMode mode)
        {
            var forecast = await forecastService.When(leafUnit, remainingItems, mode);

            return new ManualForecast(
                DatesOf(forecast),
                [],
                LikelihoodToBeDoneIn(forecast, workingDaysToTarget),
                forecast.FilterApplied,
                forecast.ExcludedSummary,
                forecast.HasSufficientData);
        }

        private IReadOnlyList<ForecastDate> DatesOf(WhenForecast forecast)
        {
            var today = clock.TodayAsUtcMidnight;
            var blackoutDays = blackoutPeriods.GetEffectiveBlackoutDays(today, FeatureForecastWindow.EndFor(today, forecast));

            return [.. ForecastDate.UsualPercentiles.Select(percentile => ForecastDate.Of(forecast, percentile, clock.Today, blackoutDays))];
        }

        private static double? LikelihoodToBeDoneIn(WhenForecast forecast, int workingDays)
            => workingDays > 0 && forecast.TotalTrials > 0 ? forecast.GetLikelihood(workingDays) : null;

        private ManualForecast WithItemCounts(ManualForecast dates, Team leafUnit, int workingDaysToTarget, ThroughputFilterMode mode)
        {
            var status = forecastThroughput.StatusOf(leafUnit, mode);
            var forecast = howManySimulation.HowMany(status.Throughput, workingDaysToTarget);

            return dates with
            {
                ItemCounts = [.. ForecastDate.UsualPercentiles.Select(percentile => ItemCountForecast.SoManyOrMore(forecast, percentile))],
                FilterApplied = status.FilterApplied,
                ExcludedSummary = status.ExcludedSummary,
                HasSufficientData = status.HasSufficientData,
            };
        }
    }
}
