using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class BlackoutConfigurationChangedMetricsInvalidationHandler(
        IUnitReader unitReader,
        ITeamMetricsService teamMetricsService,
        IPortfolioMetricsService portfolioMetricsService) : IDomainEventHandler<BlackoutConfigurationChanged>
    {
        public Task HandleAsync(BlackoutConfigurationChanged domainEvent, CancellationToken cancellationToken)
        {
            foreach (var team in unitReader.AllTeams())
            {
                teamMetricsService.InvalidateTeamMetrics(team);
            }

            foreach (var portfolio in unitReader.AllPortfolios())
            {
                portfolioMetricsService.InvalidatePortfolioMetrics(portfolio);
            }

            return Task.CompletedTask;
        }
    }
}
