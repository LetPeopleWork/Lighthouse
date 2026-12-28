using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How long the items took that a unit finished in the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class CycleTimeFields
    {
        [Cost(0)]
        [SafeToCompress]
        public CycleTimesOfDefinition GetCycleTimes([Parent] FlowMetricsOfRange range, int? definitionId = null) => CycleTimesOfDefinition.Of(range, definitionId);
    }
}
