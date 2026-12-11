using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public sealed class ForecastThroughput(
        ITeamMetricsService teamMetricsService,
        IForecastFilterRuleService filterRules,
        ILeafCapacityStore leafCapacityStore,
        ILighthouseClock clock)
        : IForecastThroughput
    {
        public ForecastThroughputStatus StatusOf(Team team, ThroughputFilterMode mode)
            => StatusOf(team, leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id)).ForecastWindowOn, mode);

        public ForecastThroughputStatus StatusOf(Team team, Func<DateOnly, ForecastWindow> windowOn, ThroughputFilterMode mode)
        {
            var window = windowOn(clock.Today);
            var finished = teamMetricsService.GetBlackoutAwareThroughputForTeam(team, window.Days.StartDate, window.Days.EndDate, ThroughputFilterMode.SkipFilter);
            var (throughput, filterApplied, excludedSummary) = filterRules.Filter(finished, window.FilterRuleSetJson, mode);

            return new ForecastThroughputStatus(throughput, filterApplied, excludedSummary, ForecastDataSufficiencyPolicy.HasEnoughData(new ForecastSample(throughput.CountPerDay)));
        }
    }
}
