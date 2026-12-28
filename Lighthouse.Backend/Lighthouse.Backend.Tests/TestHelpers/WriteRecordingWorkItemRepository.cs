using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Records every work item handed to <see cref="IWorkItemRepository"/> to be added or updated, and
    /// delegates everything - including the write itself - to the real repository. Registered in place of
    /// the production registration but wrapping it, so the adapter under observation is still the real
    /// one: this is an observation seam on a driven port, not a fake.
    /// </summary>
    public sealed class WriteRecordingWorkItemRepository(IWorkItemRepository inner, CapturedWorkItemWrites captured)
        : IWorkItemRepository
    {
        public void Add(WorkItem item)
        {
            ArgumentNullException.ThrowIfNull(item);

            captured.Record(item.ReferenceId);
            inner.Add(item);
        }

        public void Update(WorkItem item)
        {
            ArgumentNullException.ThrowIfNull(item);

            captured.Record(item.ReferenceId);
            inner.Update(item);
        }

        public IEnumerable<WorkItem> GetAll() => inner.GetAll();

        public void Remove(int id) => inner.Remove(id);

        public void RemoveWorkItemsForTeam(int teamId) => inner.RemoveWorkItemsForTeam(teamId);

        public IReadOnlyList<WorkItem> DoneItemsOfTeam(int teamId) => inner.DoneItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> DoingOrDoneItemsOfTeam(int teamId) => inner.DoingOrDoneItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> ToDoOrDoingItemsOfTeam(int teamId) => inner.ToDoOrDoingItemsOfTeam(teamId);

        public int CountToDoOrDoingItemsOfTeam(int teamId) => inner.CountToDoOrDoingItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> ItemsOfTeam(int teamId) => inner.ItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> ItemsOfLeafUnitWithIds(int leafUnitId, IReadOnlyCollection<int> ids) => inner.ItemsOfLeafUnitWithIds(leafUnitId, ids);

        public int CountItemsOfLeafUnitAlsoReadByAnother(int leafUnitId) => inner.CountItemsOfLeafUnitAlsoReadByAnother(leafUnitId);

        public DateTime? EarliestClosedDateOfTeam(int teamId) => inner.EarliestClosedDateOfTeam(teamId);

        public IReadOnlyList<WorkItem> ItemsWithParent(string parentReferenceId) => inner.ItemsWithParent(parentReferenceId);

        public Task Save() => inner.Save();
    }
}
