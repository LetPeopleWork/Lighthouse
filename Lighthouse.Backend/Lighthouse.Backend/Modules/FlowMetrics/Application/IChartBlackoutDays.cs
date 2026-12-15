using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IChartBlackoutDays
    {
        int[] DayIndices(DateTime start, DateTime end);

        ProcessBehaviourChart Annotate(ProcessBehaviourChart chart, DateTime start, DateTime end);
    }
}
