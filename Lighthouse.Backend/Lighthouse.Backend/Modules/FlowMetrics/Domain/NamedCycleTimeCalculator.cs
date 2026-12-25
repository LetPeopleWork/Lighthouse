using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// Where a named Cycle Time starts and stops along the workflow, and how many days it takes.
    /// </summary>
    public static class NamedCycleTimeCalculator
    {
        public static List<string> DisplayStatesInOrder(Unit owner)
            => owner.CategoryLists().DisplayStatesInWorkflowOrder();

        public static string ResolveBoundaryState(Unit owner, IReadOnlyList<string> statesInOrder, string boundaryState)
            => owner.CategoryLists().WorkflowEntryFor(statesInOrder, boundaryState) ?? boundaryState;

        public static IReadOnlyList<string> ScopedCumulativeStateOrder(IReadOnlyList<string> statesInOrder, string startState, string endState)
        {
            var startThreshold = PositionOf(statesInOrder, startState);
            var endThreshold = PositionOf(statesInOrder, endState);
            if (startThreshold < 0 || endThreshold <= startThreshold)
            {
                return [];
            }

            return statesInOrder.Skip(startThreshold).Take(endThreshold - startThreshold).ToList();
        }

        public static List<(int Id, string StartState, string EndState)> ResolveValidNamedDefinitions(
            Unit owner,
            IReadOnlyList<string> statesInOrder)
        {
            return owner.CycleTimeDefinitions
                .Where(owner.IsCycleTimeDefinitionValid)
                .Select(definition => (
                    definition.Id,
                    StartState: ResolveBoundaryState(owner, statesInOrder, definition.StartState),
                    EndState: ResolveBoundaryState(owner, statesInOrder, definition.EndState)))
                .ToList();
        }

        public static List<NamedCycleTimeValue> NamedValuesForItem(
            WorkItem item,
            IReadOnlyList<string> statesInOrder,
            IReadOnlyList<(int Id, string StartState, string EndState)> definitions,
            TimeZoneInfo zone)
        {
            return definitions
                .Select(definition => (definition.Id, window: NamedCycleTimeWindow(item, statesInOrder, definition.StartState, definition.EndState)))
                .Where(entry => entry.window.HasValue)
                .Select(entry => new NamedCycleTimeValue(entry.Id, InclusiveDays(entry.window!.Value, zone), entry.window.Value.End))
                .ToList();
        }

        public static int? NamedCycleTimeDays(WorkItem item, IReadOnlyList<string> statesInOrder, string startState, string endState, TimeZoneInfo zone)
        {
            var window = NamedCycleTimeWindow(item, statesInOrder, startState, endState);
            if (window == null)
            {
                return null;
            }

            return InclusiveDays(window.Value, zone);
        }

        private static int InclusiveDays((DateTime Start, DateTime End) window, TimeZoneInfo zone)
            => InstanceCalendar.DaysBothEndsCounted(InstanceCalendar.DayOf(window.Start, zone), InstanceCalendar.DayOf(window.End, zone));

        public static (DateTime Start, DateTime End)? NamedCycleTimeWindow(WorkItem item, IReadOnlyList<string> statesInOrder, string startState, string endState)
        {
            var startThreshold = PositionOf(statesInOrder, startState);
            var endThreshold = PositionOf(statesInOrder, endState);
            if (startThreshold < 0 || endThreshold <= startThreshold)
            {
                return null;
            }

            var stateEntries = OrderedStateEntries(item, statesInOrder).ToList();

            var startMoment = stateEntries
                .Where(entry => entry.Rank >= startThreshold)
                .Select(entry => (DateTime?)entry.EnteredAt)
                .FirstOrDefault();
            if (!startMoment.HasValue)
            {
                return null;
            }

            // The clock stops at the LAST forward crossing into the end boundary (an item that reaches
            // the end, is reopened below it, and reaches it again ends on the final re-close — aligning
            // with the default Cycle Time's ClosedDate and keeping a wider window from measuring shorter
            // than a narrower one). A re-stamp that never dropped below the boundary is NOT a new crossing,
            // so time spent sitting in the end state does not count towards the cycle time.
            DateTime? endMoment = null;
            var previousRank = int.MinValue;
            foreach (var entry in stateEntries)
            {
                var isForwardCrossing = previousRank < endThreshold && entry.Rank >= endThreshold;
                if (isForwardCrossing && entry.EnteredAt >= startMoment.Value)
                {
                    endMoment = entry.EnteredAt;
                }

                previousRank = entry.Rank;
            }

            if (!endMoment.HasValue)
            {
                return null;
            }

            return (startMoment.Value, endMoment.Value);
        }

        private static IEnumerable<(int Rank, DateTime EnteredAt)> OrderedStateEntries(WorkItem item, IReadOnlyList<string> statesInOrder)
        {
            var orderedTransitions = StateHistory.InOrder(item.SyncedTransitions);

            var workflowEntry = StateHistory.WorkflowEntryIntoFirstState(item, orderedTransitions);
            if (!workflowEntry.HasValue)
            {
                yield break;
            }

            var firstState = orderedTransitions.Count > 0 ? orderedTransitions[0].FromState : item.State;
            yield return (PositionOf(statesInOrder, firstState), workflowEntry.Value);

            foreach (var transition in orderedTransitions)
            {
                yield return (PositionOf(statesInOrder, transition.ToState), transition.TransitionedAt);
            }
        }

        private static int PositionOf(IReadOnlyList<string> statesInOrder, string state)
        {
            for (var index = 0; index < statesInOrder.Count; index++)
            {
                if (StateCategoryLists.IsSameState(statesInOrder[index], state))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
