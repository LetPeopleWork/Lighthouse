using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// The walk over an item's state changes that every rule about time in a state starts from.
    /// </summary>
    public static class StateHistory
    {
        public static Dictionary<int, IReadOnlyList<WorkItemStateTransition>> GroupTransitionsByItem(
            IEnumerable<(int ItemId, WorkItemStateTransition Transition)> transitions)
        {
            return transitions
                .GroupBy(entry => entry.ItemId)
                .ToDictionary(
                    group => group.Key,
                    group => (IReadOnlyList<WorkItemStateTransition>)group
                        .Select(entry => entry.Transition)
                        .OrderBy(transition => transition.TransitionedAt)
                        .ToList());
        }

        /// <summary>
        /// The state an item was in on <paramref name="asOf"/>, or null when the history says nothing
        /// about that day and the caller should keep the item's current state.
        /// </summary>
        /// <remarks>
        /// Day granularity, deliberately: a transition part-way through the end date belongs to that
        /// day, matching how GenerateWorkInProgressByDay picks the population the caller is projecting.
        ///
        /// Teams and portfolios share this rule but apply it differently — a WorkItem can be copied
        /// wholesale, whereas a Feature cannot (its copy constructor drops Forecasts / FeatureWork /
        /// Portfolios that FeatureDto needs, and the entities are EF-tracked so mutating them would
        /// write the projection back to the database). Hence one rule, two applications.
        /// </remarks>
        public static WorkItemStateTransition? ResolveStateAsOf(
            IReadOnlyList<WorkItemStateTransition> transitions, DateTime asOf)
        {
            return transitions
                .Where(transition => transition.TransitionedAt.Date <= asOf.Date)
                .OrderBy(transition => transition.TransitionedAt)
                .LastOrDefault();
        }

        public static DateTime? WorkflowEntryIntoFirstState(WorkItem item, List<WorkItemStateTransition> orderedTransitions)
        {
            var startedDate = item.StartedDate;

            // StartedDate is the entry into the first Doing state. If the first recorded state was
            // exited at or before then, it is a pre-Doing (To Do) state the item has occupied since it
            // was created — its entry is CreatedDate. Otherwise the first recorded state IS the first
            // Doing state, entered at StartedDate. This keeps the default Doing-only view anchored at
            // StartedDate while letting a named window that spans To Do states measure from creation.
            var firstStateLeftBeforeDoingStart = startedDate.HasValue
                && orderedTransitions.Count > 0
                && orderedTransitions[0].TransitionedAt <= startedDate.Value;

            return firstStateLeftBeforeDoingStart
                ? (item.CreatedDate ?? startedDate)
                : (startedDate ?? item.CreatedDate);
        }
    }
}
