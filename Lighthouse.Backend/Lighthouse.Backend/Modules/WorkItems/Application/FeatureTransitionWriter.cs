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
                .Where(transition => !existingTransitions.Exists(stored => StateTransitionRules.IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                .Select(transition => new FeatureStateTransition
                {
                    FeatureId = feature.Id,
                    FromState = transition.FromState,
                    ToState = transition.ToState,
                    TransitionedAt = transition.TransitionedAt,
                })
                .ToList();

            var removedTransitions = StateTransitionRules.MayReplaceTheStoredHistory(syncedTransitions, featureWithTransitions.TransitionsAreItsWholeHistory)
                ? existingTransitions.FindAll(stored => !syncedTransitions.Any(transition => StateTransitionRules.IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                : [];

            addedTransitions.ForEach(featureStateTransitionRepository.Add);
            removedTransitions.ForEach(featureStateTransitionRepository.Remove);

            feature.CurrentStateEnteredAt = DeriveCurrentStateEnteredAt(feature, existingTransitions.Except(removedTransitions).Concat(addedTransitions));
        }

        public Task Save() => featureStateTransitionRepository.Save();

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
