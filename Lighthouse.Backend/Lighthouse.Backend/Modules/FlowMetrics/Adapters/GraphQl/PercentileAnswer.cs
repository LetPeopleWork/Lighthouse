using HotChocolate;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The number that this percentage of the measured items does not go above.</summary>
    [GraphQLName("PercentileValue")]
    public sealed record PercentileAnswer(int Percentile, int Value)
    {
        public static IReadOnlyList<PercentileAnswer> AllOf(IEnumerable<PercentileValue> percentiles)
            => [.. percentiles.Select(percentile => new PercentileAnswer(percentile.Percentile, percentile.Value))];
    }
}
