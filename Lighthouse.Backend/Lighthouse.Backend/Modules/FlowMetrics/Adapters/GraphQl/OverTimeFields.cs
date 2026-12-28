using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What was recorded day by day for a unit within the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class OverTimeFields
    {
        private const string InvalidRequest = "invalid-request";

        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<PercentilesOfDay> GetPercentilesOverTime([Parent] FlowMetricsOfRange range, IOverTimeHistory history, OverTimePercentileMetric metric, int? horizon)
            => Recorded(history.Percentiles(range.Unit, metric.ToMetricType(), horizon, range.Start, range.End),
                days => days.Select(PercentilesOfDay.Of).ToList());

        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<LimitsOfDay>? GetProcessBehaviourOverTime([Parent] FlowMetricsOfRange range, IOverTimeHistory history, ProcessBehaviourMetric metric)
            => ProcessBehaviourReader.IsMissingOnTheLevel(metric.ToMetricType(), range.Unit.IsTeam)
                ? null
                : Recorded(history.ProcessBehavior(range.Unit, metric.ToMetricType(), range.Start, range.End),
                    days => days.Select(LimitsOfDay.Of).ToList());

        [Cost(10)]
        [SafeToCompress]
        public WithinSleOverTime GetWithinSleOverTime([Parent] FlowMetricsOfRange range, IOverTimeHistory history, int horizon)
            => Recorded(history.WithinSle(range.Unit, horizon, range.Start, range.End), WithinSleOverTime.Of);

        private static TAnswer Recorded<TDays, TAnswer>(OverTimeAnswer<TDays> answer, Func<TDays, TAnswer> read)
            => answer.Match(
                refused => throw FlowMetricsRefusals.Of(refused.Sentence(), InvalidRequest),
                () => throw FlowMetricsRefusals.Of("No such unit.", UnitRefusalCodes.NotFound),
                read);
    }
}
