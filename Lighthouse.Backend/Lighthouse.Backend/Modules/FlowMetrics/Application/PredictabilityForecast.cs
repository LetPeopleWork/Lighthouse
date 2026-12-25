using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The forecast a unit's predictability is scored on: how many items its throughput finishes in the next 30 days.
    /// </summary>
    public static class PredictabilityForecast
    {
        private const int DaysAhead = 30;

        public static ForecastPredictabilityScore ScoreOf(Throughput throughput, IHowManyForecaster forecaster)
            => new(forecaster.HowMany(throughput, DaysAhead));
    }
}
