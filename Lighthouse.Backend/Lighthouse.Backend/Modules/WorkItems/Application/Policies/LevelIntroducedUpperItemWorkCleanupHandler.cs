using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Policies
{
    /// <summary>
    /// Only the items right above the leaf units hold the work of each leaf unit. Once a level is added, the items of
    /// every upper unit that is not on that place lose it, so no reader per leaf unit goes on counting it.
    /// </summary>
    public class LevelIntroducedUpperItemWorkCleanupHandler(IUnitReader unitReader, IFeatureRepository featureRepository) : IDomainEventHandler<LevelIntroduced>
    {
        public async Task HandleAsync(LevelIntroduced domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            var offTheSecondPlace = unitReader.AllPortfolios().Where(upperUnit => LevelId.Of(upperUnit) != domainEvent.RightAboveTheLeaf);
            foreach (var item in offTheSecondPlace.SelectMany(upperUnit => featureRepository.EveryFeatureOfPortfolio(upperUnit.Id)))
            {
                item.DropWorkOfEveryLeafUnit();
            }

            await featureRepository.Save();
        }
    }
}
