using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class WorkItemBlockedTransitionRepository(LighthouseAppContext context, ILogger<WorkItemBlockedTransitionRepository> logger)
        : RepositoryBase<WorkItemBlockedTransition>(context, (lighthouseAppContext) => lighthouseAppContext.WorkItemBlockedTransitions, logger), IWorkItemBlockedTransitionRepository
    {
        public WorkItemBlockedTransition? GetOpenSpell(int workItemId)
            => GetByPredicate(transition => transition.WorkItemId == workItemId && transition.LeftAt == null);

        public Dictionary<int, WorkItemBlockedTransition> GetOpenSpellsOfLeafUnit(int leafUnitId)
            => GetAllByPredicate(transition =>
                    transition.LeftAt == null &&
                    Context.WorkItems.Any(item => item.Id == transition.WorkItemId && item.TeamId == leafUnitId))
                .ToDictionary(transition => transition.WorkItemId);

        public IReadOnlyList<int> GetWorkItemIdsWithBlockedHistory(IReadOnlyCollection<int> workItemIds)
        {
            return GetAllByPredicate(transition => workItemIds.Contains(transition.WorkItemId))
                .Select(transition => transition.WorkItemId)
                .Distinct()
                .ToList();
        }

        public IReadOnlyList<WorkItemBlockedTransition> GetBlockedTransitionsAt(DateOnly date)
        {
            var startOfDate = date.ToDateTime(TimeOnly.MinValue);
            var startOfNextDate = startOfDate.AddDays(1);

            return GetAllByPredicate(transition =>
                    transition.EnteredAt < startOfNextDate &&
                    (transition.LeftAt == null || transition.LeftAt >= startOfDate))
                .ToList();
        }
    }
}
