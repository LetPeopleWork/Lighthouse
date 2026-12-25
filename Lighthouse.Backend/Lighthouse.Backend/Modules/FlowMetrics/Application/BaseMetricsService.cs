using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public abstract class BaseMetricsService(UnitMetricsCaches caches, IHowManyForecaster forecaster, ILighthouseClock clock)
    {
        // A derived service reads the caches and the clock from here. If it used its own constructor parameters
        // instead, each of the two would be kept twice, and the compiler warns about that.
        protected UnitMetricsCaches Caches { get; } = caches;

        protected ILighthouseClock Clock { get; } = clock;

        private readonly DailyCounts dailyCounts = new(clock);

        protected record InfoMetric(int Value);

        protected ForecastPredictabilityScore GetMultiItemForecastPredictabilityScore(Throughput throughput)
        {
            var numberOfDays = 30;

            var howManyForecast = forecaster.HowMany(throughput, numberOfDays);

            return new ForecastPredictabilityScore(howManyForecast);
        }

        protected IEnumerable<TItem> InSizeChartWindow<TItem>(IEnumerable<TItem> items, DateTime startDate, DateTime endDate) where TItem : WorkItemBase
        {
            var firstDay = DateOnly.FromDateTime(startDate);
            var lastDay = DateOnly.FromDateTime(endDate);

            return items.Where(item =>
                (item.StateCategory == StateCategories.Done && dailyCounts.WasClosedBetween(item, firstDay, lastDay)) ||
                item.StateCategory == StateCategories.ToDo ||
                item.StateCategory == StateCategories.Doing);
        }
    }
}
