using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IWorkItemStateTransitionRepository
    {
        void Add(WorkItemStateTransition item);

        void Remove(WorkItemStateTransition? item);

        Task Save();

        /// <summary>Every recorded state transition of these work items, tracked. One statement however many ids are asked for.</summary>
        IReadOnlyList<WorkItemStateTransition> TransitionsOfWorkItems(IReadOnlyCollection<int> workItemIds);
    }
}
