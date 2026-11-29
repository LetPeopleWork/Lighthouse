using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    public class TeamDeletedRefreshLogCleanupHandler(IRefreshLogService refreshLogService) : IDomainEventHandler<UnitDeleted>
    {
        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            var unit = domainEvent.Unit;
            if (unit.IsTeam)
            {
                return refreshLogService.RemoveRefreshLogsForEntity(RefreshType.Team, unit.Number);
            }

            if (unit.IsPortfolio)
            {
                return refreshLogService.RemoveRefreshLogsForEntity(RefreshType.Portfolio, unit.Number);
            }

            return Task.CompletedTask;
        }
    }
}
