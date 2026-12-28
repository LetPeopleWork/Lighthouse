using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How old the items a unit finished in the range were when they left each state.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class AgePercentileFields
    {
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<StateAgePercentiles> GetAgeInStatePercentiles([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => [.. metrics.AgeInStatePercentiles(range.UnitAmong(units).Unit, range.Start, range.End).Select(StateAgePercentiles.Of)];
    }
}
