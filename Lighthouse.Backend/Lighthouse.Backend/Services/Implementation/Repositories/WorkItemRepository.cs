using System.Linq.Expressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class WorkItemRepository(LighthouseAppContext context, ILogger<WorkItemRepository> logger)
        : RepositoryBase<WorkItem>(context, (lighthouseAppContext) => lighthouseAppContext.WorkItems, logger), IWorkItemRepository
    {
        public override IEnumerable<WorkItem> GetAll()
        {
            return Context.WorkItems
                .Include(wi => wi.Team);
        }       
        
        protected override IQueryable<WorkItem> GetAllByPredicate(Expression<Func<WorkItem, bool>> predicate)
            => Context.WorkItems
                .Include(wi => wi.Team)
                .Where(predicate);

        public IReadOnlyList<WorkItem> DoneItemsOfTeam(int teamId)
            => GetAllByPredicate(i => i.TeamId == teamId && i.StateCategory == StateCategories.Done).ToList();

        public IReadOnlyList<WorkItem> DoingOrDoneItemsOfTeam(int teamId)
            => GetAllByPredicate(i => i.TeamId == teamId && (i.StateCategory == StateCategories.Doing || i.StateCategory == StateCategories.Done)).ToList();

        public IReadOnlyList<WorkItem> ToDoOrDoingItemsOfTeam(int teamId)
            => GetAllByPredicate(i => i.TeamId == teamId && (i.StateCategory == StateCategories.ToDo || i.StateCategory == StateCategories.Doing)).ToList();

        public int CountToDoOrDoingItemsOfTeam(int teamId)
            => GetAllByPredicate(i => i.TeamId == teamId && (i.StateCategory == StateCategories.Doing || i.StateCategory == StateCategories.ToDo)).Count();

        public IReadOnlyList<WorkItem> ItemsOfTeam(int teamId)
            => GetAllByPredicate(item => item.TeamId == teamId).ToList();

        public IReadOnlyList<WorkItem> ItemsOfLeafUnitWithIds(int leafUnitId, IReadOnlyCollection<int> ids)
            => GetAllByPredicate(item => item.TeamId == leafUnitId && ids.Contains(item.Id)).ToList();

        public int CountItemsOfLeafUnitAlsoReadByAnother(int leafUnitId)
            => Context.WorkItems.Count(item => item.TeamId == leafUnitId
                && Context.WorkItems.Any(other => other.ReferenceId == item.ReferenceId && other.TeamId != leafUnitId));

        public DateTime? EarliestClosedDateOfTeam(int teamId)
            => GetAllByPredicate(item => item.TeamId == teamId && item.ClosedDate != null)
                .Select(item => item.ClosedDate)
                .Min();

        public IReadOnlyList<WorkItem> ItemsWithParent(string parentReferenceId)
            => GetAllByPredicate(item => item.ParentReferenceId == parentReferenceId).ToList();

        public void RemoveWorkItemsForTeam(int teamId)
        {
            var workItems = Context.WorkItems
                .Where(wi => wi.TeamId == teamId)
                .ToList();

            foreach (var workItem in workItems)
            {
                Context.WorkItems.Remove(workItem);
            }
        }
    }
}
