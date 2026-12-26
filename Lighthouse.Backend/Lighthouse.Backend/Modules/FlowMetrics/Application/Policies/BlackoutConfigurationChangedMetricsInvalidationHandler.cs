using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class BlackoutConfigurationChangedMetricsInvalidationHandler(
        IUnitReader unitReader,
        IUnitMetrics unitMetrics) : IDomainEventHandler<BlackoutConfigurationChanged>
    {
        public Task HandleAsync(BlackoutConfigurationChanged domainEvent, CancellationToken cancellationToken)
        {
            foreach (var leafUnit in unitReader.AllTeams())
            {
                unitMetrics.DropRemembered(leafUnit);
            }

            foreach (var upperUnit in unitReader.AllPortfolios())
            {
                unitMetrics.DropRemembered(upperUnit);
            }

            return Task.CompletedTask;
        }
    }
}
