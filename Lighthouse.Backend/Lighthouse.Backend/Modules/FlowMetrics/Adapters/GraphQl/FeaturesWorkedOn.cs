
namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The number of Features worked on at the end of a range next to the number at its start.</summary>
    public sealed record FeaturesWorkedOn(int Count, MetricComparison Comparison);
}
