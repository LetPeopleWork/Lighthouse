using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application.WriteBack
{
    public class WriteBackValueCalculator(IBlackoutPeriodService blackoutPeriodService, ILighthouseClock clock)
    {
        public string? ResolveWorkItemValue(
            WriteBackValueSource source,
            WorkItemBase workItem,
            Dictionary<string, int> riskByReferenceId)
        {
            var age = workItem.WorkItemAge(clock.Zone, clock.Today);
            var cycleTime = workItem.CycleTime(clock.Zone);

            return source switch
            {
                WriteBackValueSource.WorkItemAgeCycleTime when age > 0 => age.ToString(),
                WriteBackValueSource.WorkItemAgeCycleTime when cycleTime > 0 => cycleTime.ToString(),
                // No answer means no write, not an empty one. Every in-flight item now carries a
                // number, so the only items absent from the round are a finished one, one that has
                // not started yet, and every item of a team that published no target at all.
                WriteBackValueSource.SleRisk => RiskValueFor(workItem, riskByReferenceId),
                _ => null,
            };
        }

        private static string? RiskValueFor(WorkItemBase workItem, Dictionary<string, int> riskByReferenceId)
        {
            // The bare number, so the field stays something a board can filter and sort on. An item
            // the read did not mention gets no write at all rather than a blank - on a board there is
            // no way to say "no answer", and clearing a field a coach filters on says something
            // louder and less true than leaving it.
            return riskByReferenceId.TryGetValue(workItem.ReferenceId, out var risk)
                ? risk.ToString(CultureInfo.InvariantCulture)
                : null;
        }

        public string? ResolveFeatureValue(WriteBackMappingDefinition mapping, Feature feature, ItemForecast forecast)
        {
            if (WriteBackValueSources.Start.Contains(mapping.ValueSource))
            {
                return ResolveStartValue(mapping, feature, forecast);
            }

            if (WriteBackValueSources.Completion.Contains(mapping.ValueSource))
            {
                return ResolveForecastValue(mapping, feature, forecast);
            }

            var age = feature.WorkItemAge(clock.Zone, clock.Today);
            var cycleTime = feature.CycleTime(clock.Zone);

            return mapping.ValueSource switch
            {
                WriteBackValueSource.FeatureSize => feature.Size.ToString(),
                WriteBackValueSource.WorkItemAgeCycleTime when age > 0 => age.ToString(),
                WriteBackValueSource.WorkItemAgeCycleTime when cycleTime > 0 => cycleTime.ToString(),
                _ => null,
            };
        }

        private string? ResolveForecastValue(WriteBackMappingDefinition mapping, Feature feature, ItemForecast forecast)
        {
            if (feature.StateCategory == StateCategories.Done)
            {
                return null;
            }

            return ProjectFromToday(mapping, forecast.Completion(), GetPercentileFromSource(mapping.ValueSource));
        }

        /// <summary>
        /// When work on the Feature begins. Which of the two answers that is - the day it actually began,
        /// or the day the simulation expects it to - is decided by the forecast of the item, not this service. The
        /// table shows the same verdict from the same place, so a roadmap bar cannot end up starting on a
        /// forecast while the screen beside it shows the real day.
        /// </summary>
        private string? ResolveStartValue(WriteBackMappingDefinition mapping, Feature feature, ItemForecast forecast)
        {
            var start = forecast.StartOf(feature);

            return start.Source switch
            {
                // StartedDate is a stored instant, and the day it falls on depends on
                // the zone you ask in. Formatting it directly would send the tracker the UTC day while the
                // screen shows the instance day - one apart for anything recorded late evening or early
                // morning, which is exactly when a state transition tends to be recorded.
                StartDateSource.Observed when start.ObservedDate is { } dayWorkBegan
                    => Format(mapping, InstanceCalendar.AsUtcMidnight(clock.ToInstanceDay(dayWorkBegan))),
                StartDateSource.Forecast when start.Forecast is { } startForecast
                    => ProjectFromToday(mapping, startForecast, GetPercentileFromSource(mapping.ValueSource)),

                // Nothing can be said. Writing anything here would fill the field with today's date, in
                // the same shape a real answer arrives in.
                _ => null,
            };
        }

        private string? ProjectFromToday(WriteBackMappingDefinition mapping, ForecastBase forecast, int percentile)
        {
            // Beyond the horizon there is no day anybody forecast, and with no answer there is no day at all.
            // Both write nothing: a board cannot say "neither", and a made-up date says something untrue.
            if (forecast.GetPercentile(percentile).Day is not { } daysAway)
            {
                return null;
            }

            var windowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                windowStart, FeatureForecastWindow.EndFor(windowStart, daysAway));

            return Format(mapping, blackoutPeriods.ProjectWorkingDays(windowStart, daysAway));
        }

        private static string Format(WriteBackMappingDefinition mapping, DateTime date)
        {
            // Invariant, like RiskValueFor above: a write-back runs on a background job, so the culture is
            // whatever the process happens to have. Under a non-invariant one the "/" in a custom format is
            // a separator placeholder rather than a slash, and the culture's own calendar applies - ar-SA
            // would render 2026-03-16 as 1447-09-27.
            return mapping.TargetValueType == WriteBackTargetValueType.FormattedText && !string.IsNullOrEmpty(mapping.DateFormat)
                ? date.ToString(mapping.DateFormat, CultureInfo.InvariantCulture)
                : date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static int GetPercentileFromSource(WriteBackValueSource source)
        {
            return source switch
            {
                WriteBackValueSource.ForecastPercentile50 or WriteBackValueSource.ForecastedStartPercentile50 => 50,
                WriteBackValueSource.ForecastPercentile70 or WriteBackValueSource.ForecastedStartPercentile70 => 70,
                WriteBackValueSource.ForecastPercentile85 or WriteBackValueSource.ForecastedStartPercentile85 => 85,
                WriteBackValueSource.ForecastPercentile95 or WriteBackValueSource.ForecastedStartPercentile95 => 95,
                _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Not a forecast source"),
            };
        }
    }
}
