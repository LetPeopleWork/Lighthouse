using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// How likely each item in progress of a leaf unit is to miss its service level expectation.
    /// </summary>
    public class SleRisk(
        ILogger<SleRisk> logger,
        LeafUnitItems items,
        ITeamForecastWindow forecastWindow,
        UnitMetricsCaches caches,
        ILighthouseClock clock)
        : ISleRisk
    {
        public IEnumerable<SleRiskDto> Of(Team leafUnit)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Getting SLE Risk for Unit {UnitName}", leafUnit.Name);

            // A unit that published no target has made no promise, so no item of theirs can be at
            // risk of breaking one. Answering with a list of blanks would say something different.
            if (leafUnit.ServiceLevelExpectationRange <= 0)
            {
                return [];
            }

            // The window is derived here rather than accepted as a parameter. Two callers that must
            // agree about it, and a signature that lets them disagree, is what produced a dialog
            // reading 27% against a board field reading 18 for the same item on the same day.
            var asOfDay = clock.Today;
            var history = forecastWindow.DaysOn(asOfDay, leafUnit);

            // Every input the answer depends on appears in the key. The target is the one round one
            // had to learn; the as-of day is the one that hides, because on a rolling history the
            // dates already move with the calendar and a key without it is accidentally correct. A
            // unit on fixed throughput dates has a constant window and ages that still advance every
            // midnight, so it would be served yesterday's risks until the entry expired.
            var cacheKey = $"SleRisk_{history.StartDate:yyyy-MM-dd}_{history.EndDate:yyyy-MM-dd}_{asOfDay:yyyy-MM-dd}_{leafUnit.ServiceLevelExpectationRange}";

            return caches.Of(leafUnit).GetOrCalculate(leafUnit, cacheKey, () =>
            {
                var cycleTimes = ClosedCycleTimesFor(leafUnit, history.StartDate, history.EndDate);

                return items.InProgressOn(leafUnit, clock.TodayAsUtcMidnight)
                    .Select(item => new { item.ReferenceId, Age = item.AgeOnDay(clock.Zone, asOfDay) })
                    // An item that has not started as of today has no age to ask about, and is left
                    // out rather than given a number - the same filter the age-percentile read uses.
                    .Where(item => item.Age > 0)
                    .Select(item => new SleRiskDto(
                        item.ReferenceId,
                        SleRiskCalculator.For(item.Age, leafUnit.ServiceLevelExpectationRange, cycleTimes),
                        SleRiskCalculator.FinishedItemsStillOpenAtThisAge(item.Age, cycleTimes),
                        SleRiskCalculator.FinishedItemsThatWentOnToMiss(item.Age, leafUnit.ServiceLevelExpectationRange, cycleTimes)))
                    .ToList();
            }, logger);
        }

        /// <summary>
        /// The work the risk is measured against: the same selection the cycle-time percentiles read,
        /// so a number on the chart and a number in the dialog cannot come to disagree about which
        /// work counts.
        /// </summary>
        private List<int> ClosedCycleTimesFor(Team leafUnit, DateTime startDate, DateTime endDate)
        {
            // Stryker disable once all: admitting a zero would change no answer - an item of age 1 or more is never
            // compared against one, and an age below that has no answer at all - so the guard is unkillable here and
            // still belongs, because dropping it would make this selection differ from the percentiles'.
            return items.ClosedBetween(leafUnit, startDate, endDate)
                .Select(i => i.CycleTime(clock.Zone))
                .Where(ct => ct > 0)
                .ToList();
        }
    }
}
