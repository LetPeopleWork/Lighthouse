using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    public class FeatureBlockedTransitionCloseHandler(
        IFeatureBlockedTransitionRepository transitionRepository,
        TimeProvider timeProvider,
        ILogger<FeatureBlockedTransitionCloseHandler> logger)
        : IDomainEventHandler<FeatureUnblocked>
    {
        public async Task HandleAsync(FeatureUnblocked domainEvent, CancellationToken cancellationToken)
        {
            var openSpells = transitionRepository.GetOpenSpells(domainEvent.PortfolioId, domainEvent.FeatureId);

            if (openSpells.Count == 0)
            {
                logger.LogInformation(
                    "No open blocked spell found for feature {FeatureId} in portfolio {PortfolioId}; skipping close",
                    domainEvent.FeatureId,
                    domainEvent.PortfolioId);
                return;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            foreach (var openSpell in openSpells)
            {
                openSpell.LeftAt = now;
                transitionRepository.Update(openSpell);
            }

            await transitionRepository.Save();
        }
    }
}
