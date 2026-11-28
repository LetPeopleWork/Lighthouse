using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Update;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    public class TeamDeletedForecastRetriggerHandler(IPortfolioUpdater portfolioUpdater) : IDomainEventHandler<UnitDeleted>
    {
        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            foreach (var portfolio in domainEvent.UnitsThatReferencedIt.Where(unit => unit == UnitId.ForPortfolio(unit.Number)))
            {
                portfolioUpdater.TriggerUpdate(portfolio.Number);
            }

            return Task.CompletedTask;
        }
    }
}
