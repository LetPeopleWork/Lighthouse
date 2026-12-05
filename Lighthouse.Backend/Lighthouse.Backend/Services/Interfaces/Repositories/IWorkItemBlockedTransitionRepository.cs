using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IWorkItemBlockedTransitionRepository
    {
        void Add(WorkItemBlockedTransition item);

        void Update(WorkItemBlockedTransition item);

        Task Save();

        IReadOnlyList<int> GetBlockedWorkItemIdsAt(DateOnly date);

        /// <summary>
        /// The single open (LeftAt == null) blocked spell of <paramref name="workItemId"/>, tracked, or null when
        /// the work item is not blocked now. Two open spells throw, so a second one is never opened unnoticed.
        /// </summary>
        WorkItemBlockedTransition? GetOpenSpell(int workItemId);

        /// <summary>
        /// The blocked spells that were open on <paramref name="date"/>, carrying their EnteredAt so
        /// callers can report how long an item had been blocked as of that day (UPSTREAM-7).
        /// </summary>
        IReadOnlyList<WorkItemBlockedTransition> GetBlockedTransitionsAt(DateOnly date);

        /// <summary>
        /// Which of <paramref name="workItemIds"/> have any blocked history at all. Items with none
        /// predate blocked-history capture, so a historic read has nothing to answer from and must
        /// fall back to evaluating the blocked rule live (UPSTREAM-7).
        /// </summary>
        IReadOnlyList<int> GetWorkItemIdsWithBlockedHistory(IReadOnlyCollection<int> workItemIds);
    }
}
