using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [ExtendObjectType("Unit")]
    public class UnitFlowMetricsField
    {
        [UnitRead]
        [Cost(10)]
        [SafeToCompress]
        public FlowMetricsOfRange GetFlowMetrics([Parent] UnitId unit, DateOnly from, DateOnly to) => FlowMetricsOfRange.Of(unit, from, to);
    }
}
