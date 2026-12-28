using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The estimates of a unit next to how big and how long its items turned out.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class EstimationFields
    {
        /// <summary>Null for a leaf unit, which does not compare sizes with estimates.</summary>
        [Cost(10)]
        [SafeToCompress]
        public SizeAgainstEstimateAnswer? GetSizeAgainstEstimate([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitSizeMetrics metrics)
            => range.UnitAmong(units) is PortfolioOnItsConnection upperUnit
                ? SizeAgainstEstimateAnswer.Of(metrics.AgainstEstimate(upperUnit, range.Start, range.End))
                : null;

        [Cost(10)]
        [SafeToCompress]
        public EstimateAgainstCycleTimeAnswer GetEstimateAgainstCycleTime([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => EstimateAgainstCycleTimeAnswer.Of(range, metrics.EstimationVsCycleTime(range.UnitAmong(units), range.Start, range.End));
    }
}
