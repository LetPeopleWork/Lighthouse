using HotChocolate;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The estimates of the Features of a size chart.</summary>
    [GraphQLName("SizeAgainstEstimate")]
    public sealed record SizeAgainstEstimateAnswer(
        EstimationStatus Status,
        string? EstimationUnit,
        bool UseNonNumericEstimation,
        IReadOnlyList<string> CategoryValues,
        IReadOnlyList<FeatureEstimationAnswer> FeatureEstimations)
    {
        public static SizeAgainstEstimateAnswer Of(FeatureSizeEstimationResponse estimation) => new(
            estimation.Status.ToSchema(),
            estimation.EstimationUnit,
            estimation.UseNonNumericEstimation,
            estimation.CategoryValues,
            [.. estimation.FeatureEstimations.Select(entry => new FeatureEstimationAnswer(entry.FeatureId, entry.EstimationNumericValue, entry.EstimationDisplayValue))]);
    }
}
