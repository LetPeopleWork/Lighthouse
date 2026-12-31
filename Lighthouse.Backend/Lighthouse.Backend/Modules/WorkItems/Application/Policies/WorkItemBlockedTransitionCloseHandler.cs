using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    public class WorkItemBlockedTransitionCloseHandler(
        IWorkItemBlockedTransitionRepository transitionRepository,
        TimeProvider timeProvider,
        ILogger<WorkItemBlockedTransitionCloseHandler> logger)
        : IDomainEventHandler<WorkItemUnblocked>
    {
        public async Task HandleAsync(WorkItemUnblocked domainEvent, CancellationToken cancellationToken)
        {
            var openSpells = transitionRepository.GetOpenSpells(domainEvent.WorkItemId);

            if (openSpells.Count == 0)
            {
                logger.LogInformation(
                    "No open blocked transition found for WorkItem {WorkItemId}; skipping close",
                    domainEvent.WorkItemId);
                return;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            foreach (var openSpell in openSpells)
            {
                openSpell.LeftAt = now;
                transitionRepository.Update(openSpell);
            }

            await transitionRepository.Save();
        }
    }
}
