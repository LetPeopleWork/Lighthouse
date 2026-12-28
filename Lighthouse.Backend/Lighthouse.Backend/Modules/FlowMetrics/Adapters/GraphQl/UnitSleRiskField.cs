using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How likely each item in progress of a leaf unit is to miss its Service Level Expectation, as of today.</summary>
    [ExtendObjectType("Unit")]
    public class UnitSleRiskField
    {
        [UnitRead]
        [Cost(10)]
        [SafeToCompress]
        public IEnumerable<SleRiskDto>? GetSleRisk([Parent] UnitId unit, MeasuredUnits units, ISleRisk sleRisk)
            => FlowMetricsRefusals.Found(units, unit).Unit is Team leafUnit ? sleRisk.Of(leafUnit) : null;
    }
}
