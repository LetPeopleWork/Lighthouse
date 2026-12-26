using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Answers nothing yet: the calculations are still in the services per level, and nothing in the product asks here.
    /// </summary>
    public class LeafUnitThroughputMetrics : ILeafUnitThroughputMetrics
    {
        public LeafUnitThroughputMetrics(
            ILogger<LeafUnitThroughputMetrics> logger,
            IUnitThroughput throughput,
            IHowManyForecaster forecaster,
            UnitMetricsCaches caches,
            ILighthouseClock clock)
        {
        }

        public ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode, DateOnly? asOf = null) => new();

        public ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
        {
            // A forecast without any run would score 1, which reads as perfectly predictable. One run of zero items scores 0.
            var nothingFinished = new Dictionary<int, int> { [0] = 1 };

            return new ForecastPredictabilityScore(new HowManyForecast(nothingFinished, 0, DateTime.UnixEpoch));
        }
    }
}
