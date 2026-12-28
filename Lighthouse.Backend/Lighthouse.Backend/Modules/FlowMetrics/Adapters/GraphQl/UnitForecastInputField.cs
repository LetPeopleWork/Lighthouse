using System.Security.Claims;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What a forecast of a leaf unit starts from.</summary>
    [ExtendObjectType("Unit")]
    public class UnitForecastInputField
    {
        [UnitRead]
        [Cost(10)]
        [SafeToCompress]
        public async Task<ForecastInputCandidatesDto?> GetForecastInputCandidates([Parent] UnitId unit, MeasuredUnits units, WorkedOnFeatureReader reader, ClaimsPrincipal user, CancellationToken cancellationToken)
            => FlowMetricsRefusals.Found(units, unit).Unit is Team leafUnit
                ? await reader.ForecastInputsOf(leafUnit, user, cancellationToken)
                : null;
    }
}
