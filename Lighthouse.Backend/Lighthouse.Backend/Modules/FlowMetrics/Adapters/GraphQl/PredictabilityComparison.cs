using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record PredictabilityComparison(double Score, MetricComparison Comparison)
    {
        public static PredictabilityComparison Of(PredictabilityScoreInfoDto score) => new(score.Score, MetricComparison.Of(score.Comparison));
    }
}
