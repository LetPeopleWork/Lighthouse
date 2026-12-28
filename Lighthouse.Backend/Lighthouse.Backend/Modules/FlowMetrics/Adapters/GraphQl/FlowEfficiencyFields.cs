using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How much of the time of a unit's items was not spent waiting.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class FlowEfficiencyFields
    {
        [Cost(10)]
        [SafeToCompress]
        public FlowEfficiencyAnswer GetFlowEfficiency([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => FlowEfficiencyAnswer.Of(metrics.FlowEfficiency(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
