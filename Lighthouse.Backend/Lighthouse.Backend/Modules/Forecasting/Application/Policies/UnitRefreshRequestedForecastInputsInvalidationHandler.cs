using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    public class UnitRefreshRequestedForecastInputsInvalidationHandler : IDomainEventHandler<UnitRefreshRequested>
    {
        public Task HandleAsync(UnitRefreshRequested domainEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
