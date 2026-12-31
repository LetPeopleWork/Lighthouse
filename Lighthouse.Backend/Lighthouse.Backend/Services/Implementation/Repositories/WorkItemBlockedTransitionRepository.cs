using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class WorkItemBlockedTransitionRepository(LighthouseAppContext context, ILogger<WorkItemBlockedTransitionRepository> logger)
        : RepositoryBase<WorkItemBlockedTransition>(context, (lighthouseAppContext) => lighthouseAppContext.WorkItemBlockedTransitions, logger), IWorkItemBlockedTransitionRepository
    {
        public IReadOnlyList<WorkItemBlockedTransition> GetOpenSpells(int workItemId)
            => [.. GetAllByPredicate(transition => transition.WorkItemId == workItemId && transition.LeftAt == null)
                .OrderByDescending(transition => transition.EnteredAt)];

        public Dictionary<int, WorkItemBlockedTransition> GetOpenSpellsOfLeafUnit(int leafUnitId)
            => GetAllByPredicate(transition =>
                    transition.LeftAt == null &&
                    Context.WorkItems.Any(item => item.Id == transition.WorkItemId && item.TeamId == leafUnitId))
                .AsEnumerable()
                .GroupBy(transition => transition.WorkItemId)
                .ToDictionary(spells => spells.Key, spells => spells.MaxBy(spell => spell.EnteredAt)!);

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
