using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// Carries the two fields the premium client-side throughput filter evaluates its rules against.
    /// They are not on <see cref="WorkItemDto"/> because the run chart is the only endpoint that
    /// hands the browser raw items to filter, and without them the filter has nothing to match on.
    /// </summary>
    public class RunChartWorkItemDto : WorkItemDto
    {
        public RunChartWorkItemDto(FlowItem row)
            : base(row, [])
        {
            Tags = row.Tags;
            AdditionalFieldValues = row.AdditionalFieldValues;
        }

        public IReadOnlyList<string> Tags { get; }

        public IReadOnlyDictionary<int, string?> AdditionalFieldValues { get; }
    }
}
