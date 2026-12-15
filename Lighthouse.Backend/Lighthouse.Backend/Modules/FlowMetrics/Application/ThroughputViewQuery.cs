using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class ThroughputViewQuery(ITeamMetricsService teamMetricsService) : IThroughputViewQuery
    {
        public Throughput Throughput(Team leafUnit, DateTime start, DateTime end, ThroughputView view)
        {
            return view.IsFiltered
                ? teamMetricsService.GetThroughputForTeam(leafUnit, start, end, ThroughputFilterMode.ApplyFilter)
                : teamMetricsService.GetThroughputForTeam(leafUnit, start, end);
        }

        public ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime start, DateTime end, ThroughputView view)
        {
            return view.IsFiltered
                ? teamMetricsService.GetThroughputProcessBehaviourChart(leafUnit, start, end, ThroughputFilterMode.ApplyFilter)
                : teamMetricsService.GetThroughputProcessBehaviourChart(leafUnit, start, end);
        }

        public ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime start, DateTime end, ThroughputView view)
        {
            return teamMetricsService.GetMultiItemForecastPredictabilityScoreForTeam(
                leafUnit, start, end, view.IsFiltered ? ThroughputFilterMode.ApplyFilter : ThroughputFilterMode.SkipFilter);
        }
    }
}
