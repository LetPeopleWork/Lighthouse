using HotChocolate;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [GraphQLName("FeatureEstimation")]
    public sealed record FeatureEstimationAnswer(int FeatureId, double EstimationNumericValue, string EstimationDisplayValue);
}
