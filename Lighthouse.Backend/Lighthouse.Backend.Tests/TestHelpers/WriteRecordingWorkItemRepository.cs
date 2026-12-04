using System.Linq.Expressions;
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

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken)
            => inner.ApplyConcurrencyTokenForEdit(entity, clientToken);

        public IEnumerable<WorkItem> GetAll() => inner.GetAll();

        public IQueryable<WorkItem> GetAllByPredicate(Expression<Func<WorkItem, bool>> predicate)
            => inner.GetAllByPredicate(predicate);

        public WorkItem? GetById(int id) => inner.GetById(id);

        public WorkItem? GetByPredicate(Expression<Func<WorkItem, bool>> predicate) => inner.GetByPredicate(predicate);

        public void Remove(int id) => inner.Remove(id);

        public void Remove(WorkItem? item) => inner.Remove(item);

        public void RemoveWorkItemsForTeam(int teamId) => inner.RemoveWorkItemsForTeam(teamId);

        public IReadOnlyList<WorkItem> DoneItemsOfTeam(int teamId) => inner.DoneItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> DoingOrDoneItemsOfTeam(int teamId) => inner.DoingOrDoneItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> ToDoOrDoingItemsOfTeam(int teamId) => inner.ToDoOrDoingItemsOfTeam(teamId);

        public int CountToDoOrDoingItemsOfTeam(int teamId) => inner.CountToDoOrDoingItemsOfTeam(teamId);

        public IReadOnlyList<WorkItem> ItemsOfTeam(int teamId) => inner.ItemsOfTeam(teamId);

        public DateTime? EarliestClosedDateOfTeam(int teamId) => inner.EarliestClosedDateOfTeam(teamId);

        public IReadOnlyList<WorkItem> ItemsWithParent(string parentReferenceId) => inner.ItemsWithParent(parentReferenceId);

        public bool Exists(int id) => inner.Exists(id);

        public bool Exists(Expression<Func<WorkItem, bool>> predicate) => inner.Exists(predicate);

        public Task Save() => inner.Save();
    }
}
