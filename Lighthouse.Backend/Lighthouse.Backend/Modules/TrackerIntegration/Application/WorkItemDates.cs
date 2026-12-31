using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// When an item was started and closed, read from its state changes and the unit's lists. Trackers that tell every state
    /// change share this rule, so the same work gets the same numbers whichever of them it is kept in.
    /// </summary>
    public static class WorkItemDates
    {
        /// <param name="stateChanges">Every state change of the item; the first one comes from an empty state.</param>
        /// <param name="lists">The unit's to do, doing and done lists.</param>
        /// <param name="category">Where the item is now. Only work in doing or done has started, and only work in done is closed.</param>
        public static (DateTime? Started, DateTime? Closed) From(IReadOnlyCollection<WorkItemStateTransition> stateChanges, StateCategoryLists lists, StateCategories category)
        {
            return category switch
            {
                StateCategories.Doing => (LastEntryFromOutsideDone(StateCategories.Doing), null),
                StateCategories.Done => DatesOfDoneWork(),
                _ => (null, null),
            };

            (DateTime? Started, DateTime? Closed) DatesOfDoneWork()
            {
                var closed = WorkItemCategoryCrossing.LastEntryInto(stateChanges, lists.NormalisedStatesOf(StateCategories.Done), []);
                var started = LastEntryFromOutsideDone(StateCategories.Doing);
                var wentBackToToDo = LastEntryFromOutsideDone(StateCategories.ToDo) > started;

                // Finished without a start that still counts, the work took no time. Without a start it would be missing from
                // Cycle Time altogether.
                return (wentBackToToDo ? closed : started ?? closed, closed);
            }

            // Work that is reopened had already begun, so coming back from done starts nothing.
            DateTime? LastEntryFromOutsideDone(StateCategories into)
                => WorkItemCategoryCrossing.LastEntryInto(stateChanges, lists.NormalisedStatesOf(into), lists.NormalisedStatesOf(StateCategories.Done));
        }
    }
}
