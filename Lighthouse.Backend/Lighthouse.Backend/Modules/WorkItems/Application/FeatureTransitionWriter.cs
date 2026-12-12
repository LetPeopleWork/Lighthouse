using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class FeatureTransitionWriter(IFeatureStateTransitionRepository featureStateTransitionRepository)
    {
        public sealed record FeatureWithTransitions(Feature PersistedFeature, IReadOnlyList<WorkItemStateTransition> SyncedTransitions, bool TransitionsAreItsWholeHistory);

        public void SyncFeatureStateTransitions(FeatureWithTransitions featureWithTransitions)
        {
            var feature = featureWithTransitions.PersistedFeature;
            var syncedTransitions = featureWithTransitions.SyncedTransitions;

            List<FeatureStateTransition> existingTransitions = [.. featureStateTransitionRepository.TransitionsOfFeatures([feature.Id])];

            var addedTransitions = syncedTransitions
                .Where(transition => !existingTransitions.Exists(stored => IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                .Select(transition => new FeatureStateTransition
                {
                    FeatureId = feature.Id,
                    FromState = transition.FromState,
                    ToState = transition.ToState,
                    TransitionedAt = transition.TransitionedAt,
                })
                .ToList();

            var removedTransitions = MayReplaceTheStoredHistory(syncedTransitions, featureWithTransitions.TransitionsAreItsWholeHistory)
                ? existingTransitions.FindAll(stored => !syncedTransitions.Any(transition => IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                : [];

            addedTransitions.ForEach(featureStateTransitionRepository.Add);
            removedTransitions.ForEach(featureStateTransitionRepository.Remove);

            feature.CurrentStateEnteredAt = DeriveCurrentStateEnteredAt(feature, existingTransitions.Except(removedTransitions).Concat(addedTransitions));
        }

        public Task Save() => featureStateTransitionRepository.Save();

        internal static bool IsTheSameMove(string storedToState, DateTime storedTransitionedAt, WorkItemStateTransition transition)
            => storedToState == transition.ToState && storedTransitionedAt == transition.TransitionedAt;

        // Only a whole history may stand in for what is stored. An empty one never does: a reading that
        // brought back nothing is far more likely to have lost the history than to have found none.
        internal static bool MayReplaceTheStoredHistory(IReadOnlyList<WorkItemStateTransition> syncedTransitions, bool transitionsAreItsWholeHistory)
            => transitionsAreItsWholeHistory && syncedTransitions.Count > 0;

        private static DateTime? DeriveCurrentStateEnteredAt(Feature feature, IEnumerable<FeatureStateTransition> transitions)
        {
            var matchingTransitions = transitions
                .Where(transition => transition.ToState == feature.State)
                .Select(transition => transition.TransitionedAt)
                .ToList();

            return matchingTransitions.Count == 0
                ? null
                : matchingTransitions.Max();
        }
    }
}
