using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The metrics built on a leaf unit's throughput under the filter mode the caller chooses.
    /// </summary>
    public class LeafUnitThroughputMetrics(
        ILogger<LeafUnitThroughputMetrics> logger,
        IUnitThroughput throughput,
        IHowManyForecaster forecaster,
        UnitMetricsCaches caches,
        ILighthouseClock clock)
        : ILeafUnitThroughputMetrics
    {
        private readonly ProcessBehaviourCharts processBehaviourCharts = new(clock);

        public ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode, DateOnly? asOf = null)
        {
            return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"ThroughputProcessBehaviour_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_{mode}{MetricsCacheKey.AsOfSuffix(asOf ?? clock.Today)}", () =>
            {
                return processBehaviourCharts.BuildThroughputProcessBehaviourChart(leafUnit, startDate, endDate,
                    (s, e) => throughput.FilteredNow(leafUnit, s, e, mode), asOf);
            }, logger);
        }

        public ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
        {
            return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"ForecastPredictabilityScore_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_{mode}", () =>
            {
                var filtered = throughput.WithoutBlackoutDays(leafUnit, startDate, endDate, mode);
                return PredictabilityForecast.ScoreOf(filtered, forecaster);
            }, logger);
        }
    }
}
