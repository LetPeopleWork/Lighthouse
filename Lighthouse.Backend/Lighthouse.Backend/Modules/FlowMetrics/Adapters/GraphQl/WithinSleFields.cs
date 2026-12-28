using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How many of the items a unit finished in the range kept to its Service Level Expectation.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class WithinSleFields
    {
        [Cost(10)]
        [SafeToCompress]
        public WithinSleAnswer GetWithinSle([Parent] FlowMetricsOfRange range, MeasuredUnits units, IWithinSleInfoQuery withinSle)
            => WithinSleAnswer.Of(withinSle.GetFor(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
