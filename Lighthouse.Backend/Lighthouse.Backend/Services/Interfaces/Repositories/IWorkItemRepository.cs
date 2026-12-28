using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IWorkItemRepository
    {
        IEnumerable<WorkItem> GetAll();

        void Add(WorkItem item);

        void Update(WorkItem item);

        void Remove(int id);

        Task Save();

        void RemoveWorkItemsForTeam(int teamId);

        /// <summary>The Team's work items that are Done, each with its Team, tracked.</summary>
        IReadOnlyList<WorkItem> DoneItemsOfTeam(int teamId);

        /// <summary>The Team's work items that are Doing or Done, each with its Team, tracked.</summary>
        IReadOnlyList<WorkItem> DoingOrDoneItemsOfTeam(int teamId);

        /// <summary>The Team's work items that are To Do or Doing, each with its Team, tracked.</summary>
        IReadOnlyList<WorkItem> ToDoOrDoingItemsOfTeam(int teamId);

        /// <summary>How many of the Team's work items are To Do or Doing, counted by the database.</summary>
        int CountToDoOrDoingItemsOfTeam(int teamId);

        /// <summary>Every work item of the Team, whatever its state, each with its Team, tracked.</summary>
        IReadOnlyList<WorkItem> ItemsOfTeam(int teamId);

        /// <summary>The leaf unit's work items with these ids, each with its unit, tracked.</summary>
        IReadOnlyList<WorkItem> ItemsOfLeafUnitWithIds(int leafUnitId, IReadOnlyCollection<int> ids);

        /// <summary>How many of the leaf unit's Work Items another leaf unit reads too; each still counts for both.</summary>
        int CountItemsOfLeafUnitAlsoReadByAnother(int leafUnitId);

        /// <summary>The earliest close of the Team's work items that have one, taken by the database, or null when none of them is closed.</summary>
        DateTime? EarliestClosedDateOfTeam(int teamId);

        /// <summary>The work items whose parent holds this reference id, whatever their Team, each with its Team, tracked.</summary>
        IReadOnlyList<WorkItem> ItemsWithParent(string parentReferenceId);
    }
}
