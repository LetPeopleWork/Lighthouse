using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class TeamDataRefreshedTeamMetricsUpdateHandler(
        IUnitReader unitReader,
        ITeamMetricsService teamMetricsService)
        : IDomainEventHandler<TeamDataRefreshed>
    {
        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var team = unitReader.FindTeam(domainEvent.TeamId);
            if (team == null)
            {
                return;
            }

            await teamMetricsService.UpdateTeamMetrics(team);
        }
    }
}
