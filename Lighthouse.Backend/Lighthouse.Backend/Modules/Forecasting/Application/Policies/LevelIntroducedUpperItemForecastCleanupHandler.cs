using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Forecasting.Application.Policies
{
    /// <summary>
    /// Only the items right above the leaf units are forecast per leaf unit. Once a level is added, the items of every
    /// upper unit that is not on that place lose their completion rows, so no reader per leaf unit counts them.
    /// </summary>
    public class LevelIntroducedUpperItemForecastCleanupHandler(IUnitReader unitReader, IFeatureRepository featureRepository, IItemForecastStore forecastStore)
        : IDomainEventHandler<LevelIntroduced>
    {
        public Task HandleAsync(LevelIntroduced domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            var itemIds = unitReader.AllPortfolios()
                .Where(upperUnit => LevelId.Of(upperUnit) != domainEvent.RightAboveTheLeaf)
                .SelectMany(upperUnit => featureRepository.EveryFeatureOfPortfolio(upperUnit.Id))
                .Select(item => item.Id)
                .Distinct()
                .ToList();

            return forecastStore.DropCompletionRowsOf(itemIds, cancellationToken);
        }
    }
}
