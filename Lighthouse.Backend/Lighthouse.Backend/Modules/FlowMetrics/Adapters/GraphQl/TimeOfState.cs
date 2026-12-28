using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record TimeOfState(
        string State,
        int WorkflowOrder,
        double TotalDays,
        double CompletedContributionDays,
        double OngoingContributionDays,
        int ItemCount,
        int CompletedItemCount,
        int OngoingItemCount,
        double MeanDays,
        double? MedianDays)
    {
        public static TimeOfState Of(CumulativeStateTimeStateRowDto row) => new(
            row.State,
            row.WorkflowOrder,
            row.TotalDays,
            row.CompletedContributionDays,
            row.OngoingContributionDays,
            row.ItemCount,
            row.CompletedItemCount,
            row.OngoingItemCount,
            row.MeanDays,
            row.MedianDays);
    }
}
