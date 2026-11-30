using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    /// <summary>
    /// A person asked for fresh data, so the forecasts confirmed against the old data must compute again even when the
    /// fetch brings nothing new: a Team's request forgets the inputs of every Portfolio it works for, a Portfolio's its own.
    /// </summary>
    public class UnitRefreshRequestedForecastInputsInvalidationHandler(
        IPortfolioRepository portfolioRepository,
        IForecastInputFingerprintStore fingerprintStore) : IDomainEventHandler<UnitRefreshRequested>
    {
        public Task HandleAsync(UnitRefreshRequested domainEvent, CancellationToken cancellationToken)
        {
            var unit = domainEvent.Unit;
            if (unit.IsTeam)
            {
                return fingerprintStore.Invalidate([.. portfolioRepository.GetPortfolioIdsForTeam(unit.Number).Select(UnitId.ForPortfolio)], cancellationToken);
            }

            return unit.IsPortfolio ? fingerprintStore.Invalidate([unit], cancellationToken) : Task.CompletedTask;
        }
    }
}
