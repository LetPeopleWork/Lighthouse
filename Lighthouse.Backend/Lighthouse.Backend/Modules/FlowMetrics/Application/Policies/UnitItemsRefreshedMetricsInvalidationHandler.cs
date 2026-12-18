using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class UnitItemsRefreshedMetricsInvalidationHandler(
        IUnitReader unitReader,
        IPortfolioMetricsService portfolioMetricsService) : IDomainEventHandler<UnitItemsRefreshed>
    {
        public Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var upperUnit = unitReader.FindUpperUnit(domainEvent.UnitId);
            if (upperUnit == null)
            {
                return Task.CompletedTask;
            }

            portfolioMetricsService.InvalidatePortfolioMetrics(upperUnit);
            return Task.CompletedTask;
        }
    }
}
