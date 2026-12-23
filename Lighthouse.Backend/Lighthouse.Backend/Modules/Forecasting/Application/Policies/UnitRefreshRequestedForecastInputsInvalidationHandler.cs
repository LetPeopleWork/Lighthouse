using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    /// <summary>
    /// A person asked for fresh data, so the forecasts confirmed against the old data must compute again even when the
    /// fetch brings nothing new: a Team's request forgets the inputs of every Portfolio it works for, a Portfolio's its own.
    /// </summary>
    public class UnitRefreshRequestedForecastInputsInvalidationHandler(
        IFeatureWorkReader featureWork,
        IForecastInputFingerprintStore fingerprintStore) : IDomainEventHandler<UnitRefreshRequested>
    {
        public Task HandleAsync(UnitRefreshRequested domainEvent, CancellationToken cancellationToken)
        {
            var teamIds = domainEvent.Units.Where(unit => unit.IsTeam).Select(unit => unit.Number).ToList();
            var portfoliosOfTheTeams = teamIds.Count == 0 ? [] : featureWork.GetPortfolioIdsForTeams(teamIds).Select(UnitId.ForPortfolio);
            List<UnitId> toForget = [.. domainEvent.Units.Where(unit => unit.IsUpper).Union(portfoliosOfTheTeams)];

            return toForget.Count == 0 ? Task.CompletedTask : fingerprintStore.Invalidate(toForget, cancellationToken);
        }
    }
}
