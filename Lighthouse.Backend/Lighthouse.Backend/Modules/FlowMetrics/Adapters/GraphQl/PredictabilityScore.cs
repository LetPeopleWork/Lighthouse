using HotChocolate;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The score, the number of items reached at each percentile, and how often each number came out.</summary>
    public sealed record PredictabilityScore(double Score, IReadOnlyList<PercentileCount> Percentiles, IReadOnlyList<OccurrenceCount> Results)
    {
        public static PredictabilityScore Of(ForecastPredictabilityScore score) => new(
            score.PredictabilityScore,
            [.. score.Percentiles.Select(percentile => new PercentileCount(percentile.Percentile, percentile.Value))],
            [.. score.ForecastResults.OrderBy(result => result.Key).Select(result => new OccurrenceCount(result.Key, result.Value))]);
    }

    [GraphQLName("PercentileValue")]
    public sealed record PercentileCount(int Percentile, int Value);

    public sealed record OccurrenceCount(int Value, int Count);
}
