using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Answers nothing yet: the calculations are still in the services per level, and nothing in the product asks here.
    /// </summary>
    public class LeafUnitCreatedItems : ILeafUnitCreatedItems
    {
        public LeafUnitCreatedItems(
            ILogger<LeafUnitCreatedItems> logger,
            LeafUnitItems items,
            UnitMetricsCaches caches,
            ILighthouseClock clock)
        {
        }

        public RunChartData Of(Team leafUnit, IEnumerable<string> workItemTypes, DateTime startDate, DateTime endDate) => new();
    }
}
