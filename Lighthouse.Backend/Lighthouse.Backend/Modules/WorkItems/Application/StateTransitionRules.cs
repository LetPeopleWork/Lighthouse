using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>
    /// The one diff rule by which a refresh compares the state moves a tracker sent with the ones stored, for a
    /// Feature and for a Work Item alike.
    /// </summary>
    internal static class StateTransitionRules
    {
        internal static bool IsTheSameMove(string storedToState, DateTime storedTransitionedAt, WorkItemStateTransition transition)
            => storedToState == transition.ToState && storedTransitionedAt == transition.TransitionedAt;

        // Only a whole history may stand in for what is stored. An empty one never does: a reading that
        // brought back nothing is far more likely to have lost the history than to have found none.
        internal static bool MayReplaceTheStoredHistory(IReadOnlyList<WorkItemStateTransition> syncedTransitions, bool transitionsAreItsWholeHistory)
            => transitionsAreItsWholeHistory && syncedTransitions.Count > 0;
    }
}
