using System.Security.Claims;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What a leaf unit was working on on a day. An upper unit has no such answer.</summary>
    [ExtendObjectType("FlowMetricsOnDay")]
    public class FeaturesInProgressFields
    {
        [Cost(10)]
        [SafeToCompress]
        public async Task<FeaturesInProgress?> GetFeaturesInProgress([Parent] FlowMetricsOfDay day, MeasuredUnits units, WorkedOnFeatureReader reader, FlowItemReader flowItems, ClaimsPrincipal user, CancellationToken cancellationToken)
        {
            if (day.UnitAmong(units).Unit is not Team leafUnit)
            {
                return null;
            }

            var features = await reader.InProgressOn(leafUnit, day.Start, user, cancellationToken);

            return new FeaturesInProgress(flowItems.RowsOfWorkedOn(features.Items), features.LeftOut.Count);
        }
    }
}
