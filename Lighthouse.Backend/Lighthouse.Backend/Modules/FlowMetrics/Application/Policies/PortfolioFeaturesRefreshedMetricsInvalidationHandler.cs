using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class PortfolioFeaturesRefreshedMetricsInvalidationHandler(
        IUnitReader unitReader,
        IPortfolioMetricsService portfolioMetricsService) : IDomainEventHandler<PortfolioFeaturesRefreshed>
    {
        public Task HandleAsync(PortfolioFeaturesRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var upperUnit = unitReader.FindUpperUnit(domainEvent.PortfolioId);
            if (upperUnit == null)
            {
                return Task.CompletedTask;
            }

            portfolioMetricsService.InvalidatePortfolioMetrics(upperUnit);
            return Task.CompletedTask;
        }
    }
}
