using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How many Features a leaf unit worked on over a range. An upper unit has no such answer.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class FeaturesWorkedOnFields
    {
        [Cost(10)]
        [SafeToCompress]
        public FeaturesWorkedOn? GetFeaturesWorkedOnComparison([Parent] FlowMetricsOfRange range, MeasuredUnits units, IWorkOnFeatures workOnFeatures)
        {
            if (range.UnitAmong(units).Unit is not Team leafUnit)
            {
                return null;
            }

            var found = workOnFeatures.Comparison(leafUnit, range.Start, range.End);

            return new FeaturesWorkedOn(found.Count, MetricComparison.Of(found.Comparison));
        }
    }
}
