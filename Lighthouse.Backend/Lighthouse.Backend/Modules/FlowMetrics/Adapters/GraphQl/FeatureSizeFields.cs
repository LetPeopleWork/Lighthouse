using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How big the Features of a unit are over a range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class FeatureSizeFields
    {
        [Cost(10)]
        [SafeToCompress]
        public FeatureSizesOfRange? GetFeatureSizes([Parent] FlowMetricsOfRange range) => new(range);
    }
}
