using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public class FeatureRankingService(
        IManualFeatureOrder manualFeatureOrder,
        IFeatureOrdering featureOrdering,
        IDomainEventDispatcher domainEventDispatcher) : IFeatureRankingService
    {
        public async Task<FeatureMovePlacement> PlaceAsync(int featureId, int? targetFeatureId, bool placeBefore, CancellationToken cancellationToken = default)
        {
            // The function may run again when the database retries the transaction, so it changes nothing
            // outside itself and the answer travels only as the return value.
            var placement = await manualFeatureOrder.Rearrange(
                orderKeys => Arrange(orderKeys, featureId, targetFeatureId, placeBefore),
                cancellationToken);

            if (placement == FeatureMovePlacement.Placed)
            {
                // After the commit, never inside it: the forecast reacts to a fact, and a run triggered by a
                // move that then rolled back would forecast an order nobody chose.
                await domainEventDispatcher.PublishAsync(new FeatureRankChanged(featureId), cancellationToken);
            }

            return placement;
        }

        // Returns the whole new sequence rather than the block between the two positions. Gaps, repeats and
        // Features nobody has placed are all legal, and over such a set a partial renumber is not sound: a
        // row left untouched ahead of the block can hold a larger place than the ones just written. It is
        // also what makes Move to Bottom mean the bottom: an unplaced Feature sorts last, so the tail it
        // jumps has to be given places too.
        private (FeatureMovePlacement Outcome, IReadOnlyList<int> Sequence) Arrange(IReadOnlyList<FeatureOrderKey> orderKeys, int featureId, int? targetFeatureId, bool placeBefore)
        {
            if (!orderKeys.Any(orderKey => orderKey.Id == featureId))
            {
                return (FeatureMovePlacement.FeatureNotFound, []);
            }

            if (targetFeatureId is { } target && !orderKeys.Any(orderKey => orderKey.Id == target))
            {
                return (FeatureMovePlacement.TargetNotFound, []);
            }

            var sequence = featureOrdering.Order(orderKeys).Select(orderKey => orderKey.Id).ToList();
            var indexItHeld = sequence.IndexOf(featureId);

            sequence.Remove(featureId);
            sequence.Insert(InsertionIndex(sequence, indexItHeld, targetFeatureId, placeBefore), featureId);

            return (FeatureMovePlacement.Placed, sequence);
        }

        private static int InsertionIndex(List<int> sequence, int indexItHeld, int? targetFeatureId, bool placeBefore)
        {
            // No target at all is the end of the order, which is what Move to Bottom means.
            if (targetFeatureId is not { } target)
            {
                return sequence.Count;
            }

            var targetIndex = sequence.IndexOf(target);

            // A Feature placed against itself has nowhere to go, so it goes back where it was rather than
            // to an index the caller never named.
            if (targetIndex < 0)
            {
                return Math.Min(indexItHeld, sequence.Count);
            }

            return placeBefore ? targetIndex : targetIndex + 1;
        }
    }
}
