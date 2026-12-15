using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IThroughputViewQuery
    {
        Throughput Throughput(Team leafUnit, DateTime start, DateTime end, ThroughputView view);

        ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime start, DateTime end, ThroughputView view);

        ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime start, DateTime end, ThroughputView view);
    }
}
