using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record ProcessBehaviourPoint(string XValue, double YValue, IReadOnlyList<SpecialCauseType> SpecialCauses, IReadOnlyList<int> ItemIds, bool IsBlackout)
    {
        public static ProcessBehaviourPoint Of(ProcessBehaviourChartDataPoint point)
            => new(point.XValue, point.YValue, [.. point.SpecialCauses], point.WorkItemIds, point.IsBlackout);
    }
}
