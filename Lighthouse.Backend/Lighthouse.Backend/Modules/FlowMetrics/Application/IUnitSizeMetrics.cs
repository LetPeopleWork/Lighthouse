using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The sizes of a unit's items. The last two questions exist for an upper unit only.</summary>
    public interface IUnitSizeMetrics
    {
        /// <summary>The items a size chart shows for a period: the ones closed in it, and every item that is still open.</summary>
        IEnumerable<Feature> ForSizeChart(Unit unit, DateTime startDate, DateTime endDate);

        IEnumerable<PercentileValue> Percentiles(Unit unit, DateTime startDate, DateTime endDate);

        /// <summary>The percentiles of the period next to those of the period of the same length right before it.</summary>
        FeatureSizePercentilesInfoDto PercentilesComparison(Unit unit, DateTime startDate, DateTime endDate);

        ProcessBehaviourChart ProcessBehaviour(Portfolio upperUnit, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        FeatureSizeEstimationResponse AgainstEstimate(PortfolioOnItsConnection upperUnitOnItsConnection, DateTime startDate, DateTime endDate);
    }
}
