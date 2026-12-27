using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [ExtendObjectType("Unit")]
    public class UnitFlowMetricsOnDayField
    {
        [UnitRead]
        [Cost(10)]
        [SafeToCompress]
        public FlowMetricsOfDay GetFlowMetricsOn([Parent] UnitId unit, DateOnly day) => new(unit, day);
    }
}
