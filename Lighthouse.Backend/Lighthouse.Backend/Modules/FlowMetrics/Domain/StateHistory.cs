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
                    group => (IReadOnlyList<WorkItemStateTransition>)InOrder(group.Select(entry => entry.Transition)));
        }

        /// <summary>
        /// The changes from the earliest to the latest. Every rule that walks them takes its order from here.
        /// </summary>
        public static List<WorkItemStateTransition> InOrder(IEnumerable<WorkItemStateTransition> transitions)
        {
            return transitions.OrderBy(transition => transition.TransitionedAt).ToList();
        }

        /// <summary>
        /// When the item last left <paramref name="state"/>, or null when it never did.
        /// </summary>
        public static DateTime? LastExitFrom(IEnumerable<WorkItemStateTransition> transitions, string state)
        {
            return transitions
                .Where(transition => transition.FromState == state)
                .Select(transition => (DateTime?)transition.TransitionedAt)
                .Max();
        }

        /// <summary>
        /// The state an item was in on <paramref name="asOf"/> and when it entered it, or null when the history says
        /// nothing about that day and the caller should keep the item's current state.
        /// </summary>
        /// <remarks>
        /// Day granularity, deliberately: a change part-way through the end date belongs to that day, as it does when
        /// the items in progress on that day are picked. A change falls on its day in <paramref name="zone"/>, while
        /// <paramref name="asOf"/> already stands for a calendar day and is not converted. Leaf units write the answer onto a copy of the item. Upper
        /// units cannot: a copy of a Feature loses data the answer needs, and writing onto the stored Feature would
        /// save the past state to the database.
        /// </remarks>
        public static (string State, DateTime EnteredAt)? ResolveStateAsOf(
            IReadOnlyList<WorkItemStateTransition> transitions, DateTime asOf, TimeZoneInfo zone)
        {
            var askedDay = DateOnly.FromDateTime(asOf);
            var reachedByThen = InOrder(transitions.Where(transition => InstanceCalendar.DayOf(transition.TransitionedAt, zone) <= askedDay));

            return reachedByThen.Count == 0 ? null : (reachedByThen[^1].ToState, reachedByThen[^1].TransitionedAt);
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
