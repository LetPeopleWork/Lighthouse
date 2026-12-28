using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record TimePerState(IReadOnlyList<TimeOfState> States)
    {
        public static TimePerState Of(CumulativeStateTimeDto time) => new([.. time.States.Select(TimeOfState.Of)]);
    }
}
