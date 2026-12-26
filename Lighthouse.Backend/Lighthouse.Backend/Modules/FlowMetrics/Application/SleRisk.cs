using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Answers nothing yet: the calculations are still in the services per level, and nothing in the product asks here.
    /// </summary>
    public class SleRisk : ISleRisk
    {
        public SleRisk(
            ILogger<SleRisk> logger,
            LeafUnitItems items,
            ITeamForecastWindow forecastWindow,
            UnitMetricsCaches caches,
            ILighthouseClock clock)
        {
        }

        public IEnumerable<SleRiskDto> Of(Team leafUnit) => [];
    }
}
