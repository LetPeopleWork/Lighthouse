using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class ChartBlackoutDays(IBlackoutPeriodService blackoutPeriodService) : IChartBlackoutDays
    {
        public int[] DayIndices(DateTime start, DateTime end)
        {
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(start, end);
            return [.. blackoutPeriods.GetBlackoutDayIndices(start, end).Order()];
        }

        public ProcessBehaviourChart Annotate(ProcessBehaviourChart chart, DateTime start, DateTime end)
        {
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(start, end);
            return blackoutPeriods.AnnotateBlackoutDays(chart);
        }
    }
}
