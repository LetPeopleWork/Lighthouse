using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The age percentiles of one state. The state is named in the unit's own words.</summary>
    public sealed record StateAgePercentiles(string State, IReadOnlyList<PercentileAnswer> Percentiles)
    {
        public static StateAgePercentiles Of(AgeInStatePercentilesDto state) => new(state.State, PercentileAnswer.AllOf(state.Percentiles));
    }
}
