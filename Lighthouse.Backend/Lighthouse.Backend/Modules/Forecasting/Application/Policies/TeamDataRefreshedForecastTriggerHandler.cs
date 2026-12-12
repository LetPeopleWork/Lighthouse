using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    public class TeamDataRefreshedForecastTriggerHandler(
        IFeatureWorkReader featureWork,
        IForecastUpdater forecastUpdater) : IDomainEventHandler<TeamDataRefreshed>
    {
        public Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            foreach (var portfolioId in featureWork.GetPortfolioIdsForTeam(domainEvent.TeamId))
            {
                forecastUpdater.TriggerUpdate(portfolioId);
            }

            return Task.CompletedTask;
        }
    }
}
