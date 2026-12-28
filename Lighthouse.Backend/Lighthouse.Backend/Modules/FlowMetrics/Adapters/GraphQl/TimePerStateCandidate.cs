using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record TimePerStateCandidate(int WorkItemId, string ReferenceId, string Title, string WorkItemType)
    {
        public static IReadOnlyList<TimePerStateCandidate> AllOf(CumulativeStateTimeCandidatesDto candidates)
            => [.. candidates.Items.Select(item => new TimePerStateCandidate(item.WorkItemId, item.ReferenceId, item.Title, item.WorkItemType))];
    }
}
