using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public class FeatureRankSeeder(IManualFeatureOrder manualFeatureOrder, IFeatureOrdering featureOrdering) : IFeatureRankSeeder
    {
        public async Task SeedMissingRanks()
        {
            // Deliberately the sequence the tracker gave rather than the one this instance reads by. The
            // places being handed out here are the first places there have ever been, so asking who owns
            // the order would sort by a column that is still empty and renumber everything in row order.
            await manualFeatureOrder.FillEmptyPlaces(orderKeys => featureOrdering.OrderBySourceOrder(orderKeys)
                .Where(orderKey => orderKey.ManualRank is null)
                .Select(orderKey => orderKey.Id)
                .ToList());
        }
    }
}
