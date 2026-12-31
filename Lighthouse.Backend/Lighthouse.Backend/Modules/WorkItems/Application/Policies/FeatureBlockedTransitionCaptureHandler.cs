using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    public class FeatureBlockedTransitionCaptureHandler(
        IFeatureBlockedTransitionRepository transitionRepository,
        TimeProvider timeProvider,
        ILogger<FeatureBlockedTransitionCaptureHandler> logger)
        : IDomainEventHandler<FeatureBlocked>
    {
        public async Task HandleAsync(FeatureBlocked domainEvent, CancellationToken cancellationToken)
        {
            if (transitionRepository.GetOpenSpells(domainEvent.PortfolioId, domainEvent.FeatureId).Count > 0)
            {
                logger.LogInformation(
                    "Feature {FeatureId} in portfolio {PortfolioId} already has an open blocked spell; skipping capture",
                    domainEvent.FeatureId,
                    domainEvent.PortfolioId);
                return;
            }

            var transition = new FeatureBlockedTransition
            {
                FeatureId = domainEvent.FeatureId,
                PortfolioId = domainEvent.PortfolioId,
                PortfolioLevelId = domainEvent.PortfolioLevel.Id,
                EnteredAt = timeProvider.GetUtcNow().UtcDateTime,
                LeftAt = null,
            };

            transitionRepository.Add(transition);
            await transitionRepository.Save();
        }
    }
}
