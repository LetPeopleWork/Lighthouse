using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>How a unit shows a card: its fields as they are written, and its state and dates read through the unit's own lists.</summary>
    internal static class CardItem
    {
        public static WorkItem For(Card card, Team unit)
        {
            var category = unit.MapStateToStateCategory(card.State.Name);
            var (started, closed) = WorkItemDates.From(card.History, unit.CategoryLists(), category);
            var item = new WorkItem(
                new WorkItemBase
                {
                    ReferenceId = card.Id,
                    Name = card.Title,
                    Type = card.Type,
                    State = unit.MapRawStateToMappedName(card.State.Name),
                    StateCategory = category,
                    Tags = [.. card.Labels],
                    Order = card.Order ?? string.Empty,
                    Url = card.Url,
                    CreatedDate = card.Created,
                    StartedDate = started,
                    ClosedDate = closed,
                    SyncedTransitions = WorkItemStateTransitionMapper.MapToMappedStates(card.History, unit),
                    TransitionsAreItsWholeHistory = true,
                },
                unit);
            HangUnderItsParent(item, card.Parent ?? string.Empty);
            return item;
        }

        // A card names its parent in one field, so there is only one source to choose from.
        private static void HangUnderItsParent(WorkItem item, string parent)
        {
            var readings = ParentReadings.Of(new ParentReadingAt(ParentSourceEntry.TrackerParent, ParentReading.TrackersOwn(parent)));
            ParentSourceSelector.HangUnder(item, readings, ParentSourceSelector.ChooseProvisionally(readings, ParentNarrowing.Narrow));
        }
    }
}
