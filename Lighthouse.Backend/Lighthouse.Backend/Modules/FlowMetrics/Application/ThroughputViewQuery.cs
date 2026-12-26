using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class ThroughputViewQuery(
        IUnitThroughput throughput,
        IUnitMetrics unitMetrics,
        ILeafUnitThroughputMetrics leafUnitMetrics)
        : IThroughputViewQuery
    {
        public Throughput Throughput(Team leafUnit, DateTime start, DateTime end, ThroughputView view)
        {
            return view.IsFiltered
                ? throughput.Of(leafUnit, start, end, ThroughputFilterMode.ApplyFilter)
                : throughput.Of(leafUnit, start, end);
        }

        public ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime start, DateTime end, ThroughputView view)
        {
            return view.IsFiltered
                ? leafUnitMetrics.ProcessBehaviour(leafUnit, start, end, ThroughputFilterMode.ApplyFilter)
                : unitMetrics.ThroughputProcessBehaviour(leafUnit, start, end);
        }

        public ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime start, DateTime end, ThroughputView view)
        {
            return leafUnitMetrics.PredictabilityScore(
                leafUnit, start, end, view.IsFiltered ? ThroughputFilterMode.ApplyFilter : ThroughputFilterMode.SkipFilter);
        }
    }
}
