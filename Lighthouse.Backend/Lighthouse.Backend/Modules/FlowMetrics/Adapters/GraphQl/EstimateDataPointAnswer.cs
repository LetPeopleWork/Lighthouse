using HotChocolate;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The closed items that share one estimate and one Cycle Time.</summary>
    [GraphQLName("EstimateDataPoint")]
    public sealed record EstimateDataPointAnswer(IReadOnlyList<int> WorkItemIds, double EstimationNumericValue, string EstimationDisplayValue, int CycleTime);
}
