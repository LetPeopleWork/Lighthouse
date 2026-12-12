using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class WorkItemTransitionWriter(IWorkItemStateTransitionRepository stateTransitionRepository)
    {
        public sealed record WorkItemWithTransitions(WorkItem PersistedItem, IReadOnlyList<WorkItemStateTransition> SyncedTransitions, bool TransitionsAreItsWholeHistory);

        /// <returns>The transitions that are moves the item made, as opposed to corrections of a stored one.</returns>
        public List<WorkItemStateTransition> SyncStateTransitions(WorkItemWithTransitions syncedItem)
        {
            var workItem = syncedItem.PersistedItem;
            var syncedTransitions = syncedItem.SyncedTransitions;

            List<WorkItemStateTransition> existingTransitions = [.. stateTransitionRepository.TransitionsOfWorkItems([workItem.Id])];

            var addedTransitions = syncedTransitions
                .Where(transition => !existingTransitions.Exists(stored => StateTransitionRules.IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                .Select(transition => new WorkItemStateTransition
                {
                    WorkItemId = workItem.Id,
                    FromState = transition.FromState,
                    ToState = transition.ToState,
                    TransitionedAt = transition.TransitionedAt,
                })
                .ToList();

            var removedTransitions = StateTransitionRules.MayReplaceTheStoredHistory(syncedTransitions, syncedItem.TransitionsAreItsWholeHistory)
                ? existingTransitions.FindAll(stored => !syncedTransitions.Any(transition => StateTransitionRules.IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                : [];

            addedTransitions.ForEach(stateTransitionRepository.Add);
            removedTransitions.ForEach(stateTransitionRepository.Remove);

            workItem.CurrentStateEnteredAt = DeriveCurrentStateEnteredAt(workItem, existingTransitions.Except(removedTransitions).Concat(addedTransitions));

            return WithoutCorrections(addedTransitions, removedTransitions);
        }

        public Task Save() => stateTransitionRepository.Save();

        internal static IReadOnlyList<WorkItemStateTransition> WithSyncDeltaTransition(
            IWorkTrackingConnector connector,
            WorkTrackingSystemConnection connection,
            WorkItem persistedItem,
            IReadOnlyList<WorkItemStateTransition> syncedTransitions,
            string? priorState,
            DateTime syncTime)
        {
            if (connector.SupportsTransitionHistory(connection))
            {
                return syncedTransitions;
            }

            if (string.IsNullOrEmpty(priorState) || string.Equals(priorState, persistedItem.State, StringComparison.Ordinal))
            {
                return syncedTransitions;
            }

            var syntheticTransition = new WorkItemStateTransition
            {
                FromState = priorState,
                ToState = persistedItem.State,
                TransitionedAt = syncTime,
            };

            return [.. syncedTransitions, syntheticTransition];
        }

        // A row added in the same refresh that drops a row for the same move is that move with its time
        // corrected, not a move the item made. This also takes a genuine second move between the same two
        // states for a correction when the same reading drops a row for that move; the history cannot tell
        // the two apart.
        private static List<WorkItemStateTransition> WithoutCorrections(List<WorkItemStateTransition> addedTransitions, List<WorkItemStateTransition> removedTransitions)
        {
            var notYetCorrected = new List<WorkItemStateTransition>(removedTransitions);
            var moves = new List<WorkItemStateTransition>();

            foreach (var added in addedTransitions)
            {
                var corrected = notYetCorrected.Find(removed => removed.FromState == added.FromState && removed.ToState == added.ToState);
                if (corrected == null)
                {
                    moves.Add(added);
                }
                else
                {
                    notYetCorrected.Remove(corrected);
                }
            }

            return moves;
        }

        private static DateTime? DeriveCurrentStateEnteredAt(WorkItem workItem, IEnumerable<WorkItemStateTransition> transitions)
        {
            var matchingTransitions = transitions
                .Where(transition => transition.ToState == workItem.State)
                .Select(transition => transition.TransitionedAt)
                .ToList();

            return matchingTransitions.Count == 0
                ? null
                : matchingTransitions.Max();
        }
    }
}
