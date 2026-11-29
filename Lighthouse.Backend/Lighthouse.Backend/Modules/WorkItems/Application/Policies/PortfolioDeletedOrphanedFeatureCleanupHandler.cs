using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    public class PortfolioDeletedOrphanedFeatureCleanupHandler(IOrphanedFeatureCleanupService orphanedFeatureCleanupService) : IDomainEventHandler<UnitDeleted>
    {
        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            // Only a Portfolio holds Features, so only its deletion can leave one in no Portfolio.
            if (!domainEvent.Unit.IsPortfolio)
            {
                return Task.CompletedTask;
            }

            return orphanedFeatureCleanupService.CleanupAsync(cancellationToken);
        }
    }
}
