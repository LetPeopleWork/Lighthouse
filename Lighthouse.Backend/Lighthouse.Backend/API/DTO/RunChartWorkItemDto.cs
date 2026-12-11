using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// Carries the two fields the premium client-side throughput filter evaluates its rules against.
    /// They are not on <see cref="WorkItemDto"/> because the run chart is the only endpoint that
    /// hands the browser raw items to filter, and without them the filter has nothing to match on.
    /// </summary>
    public class RunChartWorkItemDto : WorkItemDto
    {
        /// <param name="asOf">
        /// Anchors Work Item Age on that day rather than today. Work in progress over time passes the
        /// end of the range, matching what the aging chart plots; the throughput and arrivals charts
        /// omit it and stay anchored on today.
        /// </param>
        public RunChartWorkItemDto(WorkItemBase workItem, ILighthouseClock clock, bool isBlocked, DateTime? asOf = null)
            : base(workItem, clock, isBlocked, [], null, AgeAnchorFor(workItem, asOf))
        {
            Tags = workItem.Tags;
            AdditionalFieldValues = workItem.AdditionalFieldValues;
        }

        /// <summary>
        /// Work in progress over time also holds the items that closed inside the range, on the days
        /// they were still open. Asking how old one of those is on the last day of the range counts
        /// days after it finished, so only an item that is still open gets anchored to a day; a closed
        /// one falls back to the age every other endpoint reports for it, which is none.
        /// </summary>
        private static DateTime? AgeAnchorFor(WorkItemBase workItem, DateTime? asOf)
        {
            return workItem.StateCategory == StateCategories.Doing ? asOf : null;
        }

        public IReadOnlyList<string> Tags { get; }

        public IReadOnlyDictionary<int, string?> AdditionalFieldValues { get; }
    }
}
