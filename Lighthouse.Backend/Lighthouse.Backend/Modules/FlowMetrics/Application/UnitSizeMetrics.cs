using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Answers nothing yet: the calculations are still in the services per level, and nothing in the product asks here.
    /// </summary>
    public class UnitSizeMetrics : IUnitSizeMetrics
    {
        public UnitSizeMetrics(
            ILogger<UnitSizeMetrics> logger,
            UpperUnitItems upperUnitItems,
            ItemSizes sizes,
            IFeatureRepository features,
            UnitMetricsCaches caches,
            ILighthouseClock clock)
        {
        }

        public IEnumerable<Feature> ForSizeChart(Unit unit, DateTime startDate, DateTime endDate) => [];

        public IEnumerable<PercentileValue> Percentiles(Unit unit, DateTime startDate, DateTime endDate) => [];

        public FeatureSizePercentilesInfoDto PercentilesComparison(Unit unit, DateTime startDate, DateTime endDate)
            => new([], new InfoWidgetComparisonDto("none", string.Empty, null, null, null, null, null, null));

        public ProcessBehaviourChart ProcessBehaviour(Portfolio upperUnit, DateTime startDate, DateTime endDate, DateOnly? asOf = null) => new();

        public FeatureSizeEstimationResponse AgainstEstimate(PortfolioOnItsConnection upperUnitOnItsConnection, DateTime startDate, DateTime endDate)
            => new(EstimationVsCycleTimeStatus.NoData, null, false, [], []);
    }
}
