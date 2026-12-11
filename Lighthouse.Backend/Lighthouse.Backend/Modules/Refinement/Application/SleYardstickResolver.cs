using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    public sealed class SleYardstickResolver(ITeamMetricsService teamMetricsService, ILeafCapacityStore leafCapacityStore, ILighthouseClock clock)
    {
        private const int FallbackPercentile = 85;

        public Yardstick For(Team team)
        {
            // A probability without a number of days, or days without a probability, promises nothing.
            if (team.ServiceLevelExpectationProbability > 0 && team.ServiceLevelExpectationRange > 0)
            {
                return new Yardstick(YardstickSource.Sle, team.ServiceLevelExpectationRange, team.ServiceLevelExpectationProbability);
            }

            return CycleTimeFallbackFor(team);
        }

        private Yardstick CycleTimeFallbackFor(Team team)
        {
            var window = leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id)).ForecastWindowOn(clock.Today).Days;
            var fallback = teamMetricsService
                .GetCycleTimePercentilesForTeam(team, window.StartDate, window.EndDate)
                .FirstOrDefault(percentile => percentile.Percentile == FallbackPercentile);

            // With nothing finished in the window the percentile comes back as zero days, which is not a
            // number anyone could size against.
            if (fallback is null || fallback.Value <= 0)
            {
                return Yardstick.None;
            }

            return new Yardstick(YardstickSource.CycleTimeFallback, fallback.Value, FallbackPercentile);
        }
    }
}
