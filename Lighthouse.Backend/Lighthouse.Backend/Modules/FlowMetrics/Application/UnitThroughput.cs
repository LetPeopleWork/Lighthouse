using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class UnitThroughput(
        UnitItems items,
        UnitMetricsCaches caches,
        IBlackoutPeriodService blackoutPeriods,
        IThroughputFilter filter,
        ILighthouseClock clock,
        ILogger<UnitThroughput> logger)
        : IUnitThroughput
    {
        private readonly DailyCounts dailyCounts = new(clock);

        public Throughput Of(Unit unit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Throughput for {UnitName} between {StartDate} and {EndDate}", unit.Name, startDate.Date, endDate.Date);

            return Remembered(unit, $"Throughput_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                dailyCounts.GenerateThroughput(startDate, endDate, items.ClosedBetween(unit, startDate, endDate)));
        }

        public Throughput Of(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
        {
            return mode == ThroughputFilterMode.SkipFilter
                ? Of(leafUnit, startDate, endDate)
                : Remembered(leafUnit, $"Throughput_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_{mode}", () => FilteredNow(leafUnit, startDate, endDate, mode));
        }

        public Throughput FilteredNow(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
            => filter.Filter(Of(leafUnit, startDate, endDate), leafUnit, mode).Throughput;

        public Throughput WithoutBlackoutDays(Unit unit, DateTime startDate, DateTime endDate)
        {
            // Not remembered for an upper unit: the score built from it is, and nothing else asks for it.
            return unit is Team leafUnit
                ? Remembered(leafUnit, $"BlackoutAwareThroughput_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () => WithoutTheBlackoutDaysOf(leafUnit, startDate, endDate))
                : WithoutTheBlackoutDaysOf(unit, startDate, endDate);
        }

        public Throughput WithoutBlackoutDays(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
        {
            return mode == ThroughputFilterMode.SkipFilter
                ? WithoutBlackoutDays(leafUnit, startDate, endDate)
                : Remembered(leafUnit, $"BlackoutAwareThroughput_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_{mode}", () =>
                    filter.Filter(WithoutBlackoutDays(leafUnit, startDate, endDate), leafUnit, mode).Throughput);
        }

        private Throughput WithoutTheBlackoutDaysOf(Unit unit, DateTime startDate, DateTime endDate)
        {
            var blackoutDays = blackoutPeriods.GetEffectiveBlackoutDays(startDate, endDate).GetBlackoutDayIndices(startDate, endDate);

            return Of(unit, startDate, endDate).WithoutDays(blackoutDays);
        }

        private Throughput Remembered(Unit unit, string metric, Func<Throughput> calculate)
            => caches.Of(unit).GetOrCalculate(unit, metric, calculate, logger);
    }
}
