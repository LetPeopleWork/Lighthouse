using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The metrics built on a leaf unit's throughput, with its throughput filter applied as the caller chooses.</summary>
    public interface ILeafUnitThroughputMetrics
    {
        ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode, DateOnly? asOf = null);

        ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode);
    }
}
