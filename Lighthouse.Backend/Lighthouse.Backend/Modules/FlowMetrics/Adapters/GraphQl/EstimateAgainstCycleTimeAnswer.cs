using HotChocolate;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>Estimates next to the Cycle Times of the items closed in a range. The items are added by the class that reads them.</summary>
    [GraphQLName("EstimateAgainstCycleTime")]
    public sealed record EstimateAgainstCycleTimeAnswer(
        EstimationStatus Status,
        EstimationVsCycleTimeDiagnostics Diagnostics,
        string? EstimationUnit,
        bool UseNonNumericEstimation,
        IReadOnlyList<string> CategoryValues,
        IReadOnlyList<EstimationVsCycleTimeDataPoint> DataPoints)
    {
        [GraphQLIgnore]
        public FlowMetricsOfRange Range { get; private init; } = default!;

        public static EstimateAgainstCycleTimeAnswer Of(FlowMetricsOfRange range, EstimationVsCycleTimeResponse comparison) => new(
            comparison.Status.ToSchema(),
            comparison.Diagnostics,
            comparison.EstimationUnit,
            comparison.UseNonNumericEstimation,
            comparison.CategoryValues,
            comparison.DataPoints)
        {
            Range = range,
        };
    }
}
