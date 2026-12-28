using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The score, the number of items reached at each percentile, and how often each number came out.</summary>
    public sealed record PredictabilityScore(double Score, IReadOnlyList<PercentileAnswer> Percentiles, IReadOnlyList<OccurrenceCount> Results)
    {
        public static PredictabilityScore Of(ForecastPredictabilityScore score) => new(
            score.PredictabilityScore,
            PercentileAnswer.AllOf(score.Percentiles),
            [.. score.ForecastResults.OrderBy(result => result.Key).Select(result => new OccurrenceCount(result.Key, result.Value))]);
    }

    public sealed record OccurrenceCount(int Value, int Count);
}
