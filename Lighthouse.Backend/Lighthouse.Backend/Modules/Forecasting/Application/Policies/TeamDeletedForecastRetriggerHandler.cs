using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    public class TeamDeletedForecastRetriggerHandler(IUnitRefresh unitRefresh) : IDomainEventHandler<UnitDeleted>
    {
        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            foreach (var portfolio in domainEvent.UnitsThatReferencedIt.Where(unit => unit.IsPortfolio))
            {
                unitRefresh.TriggerUpdate(portfolio);
            }

            return Task.CompletedTask;
        }
    }
}
