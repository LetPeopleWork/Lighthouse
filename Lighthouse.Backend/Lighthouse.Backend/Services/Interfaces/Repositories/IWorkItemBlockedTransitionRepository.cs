using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IWorkItemBlockedTransitionRepository
    {
        void Add(WorkItemBlockedTransition item);

        void Update(WorkItemBlockedTransition item);

        Task Save();

        /// <summary>
        /// The open blocked spells of <paramref name="workItemId"/>, tracked, the latest start first, and none when it is not
        /// blocked now. A second one is never opened, but stored data may hold one, and then both have to be closed.
        /// </summary>
        IReadOnlyList<WorkItemBlockedTransition> GetOpenSpells(int workItemId);

        /// <summary>
        /// The open blocked spell of each blocked work item of <paramref name="leafUnitId"/>, keyed by work item id, for a read
        /// or a refresh that asks about many items at once. Of two open spells of one item it is the one that started last.
        /// </summary>
        Dictionary<int, WorkItemBlockedTransition> GetOpenSpellsOfLeafUnit(int leafUnitId);

        /// <summary>
        /// The blocked spells that were open on <paramref name="date"/>, carrying their EnteredAt so
        /// callers can report how long an item had been blocked as of that day.
        /// </summary>
        IReadOnlyList<WorkItemBlockedTransition> GetBlockedTransitionsAt(DateOnly date);

        /// <summary>
        /// Which of <paramref name="workItemIds"/> have any blocked history at all. Items with none
        /// predate blocked-history capture, so a historic read has nothing to answer from and must
        /// fall back to evaluating the blocked rule live.
        /// </summary>
        IReadOnlyList<int> GetWorkItemIdsWithBlockedHistory(IReadOnlyCollection<int> workItemIds);
    }
}
