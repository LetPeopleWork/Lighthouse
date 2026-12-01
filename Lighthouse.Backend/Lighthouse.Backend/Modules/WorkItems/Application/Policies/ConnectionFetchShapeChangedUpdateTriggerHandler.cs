using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    public class ConnectionFetchShapeChangedUpdateTriggerHandler(
        IUnitRefresh unitRefresh,
        ILogger<ConnectionFetchShapeChangedUpdateTriggerHandler> logger) : IDomainEventHandler<ConnectionFetchShapeChanged>
    {
        public Task HandleAsync(ConnectionFetchShapeChanged domainEvent, CancellationToken cancellationToken)
        {
            logger.LogInformation(
                "Connection {ConnectionId} changed what its Teams and Portfolios download: updating {TeamCount} Teams and {PortfolioCount} Portfolios",
                domainEvent.ConnectionId,
                domainEvent.TeamIds.Count,
                domainEvent.PortfolioIds.Count);

            // Teams are queued first, so unless one is already running when the change arrives, a Portfolio
            // updating in the same round forecasts over Team data that already carries the changed fields.
            foreach (var teamId in domainEvent.TeamIds)
            {
                unitRefresh.TriggerUpdate(UnitId.ForTeam(teamId));
            }

            foreach (var portfolioId in domainEvent.PortfolioIds)
            {
                unitRefresh.TriggerUpdate(UnitId.ForPortfolio(portfolioId));
            }

            return Task.CompletedTask;
        }
    }
}
