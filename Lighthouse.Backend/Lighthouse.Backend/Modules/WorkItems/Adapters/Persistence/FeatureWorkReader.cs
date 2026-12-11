using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    public sealed class FeatureWorkReader(LighthouseAppContext context) : IFeatureWorkReader
    {
        public async Task<IReadOnlyList<Feature>> FeaturesWithTheirWork(IReadOnlyCollection<int> featureIds)
        {
            if (featureIds.Count == 0)
            {
                return [];
            }

            return await context.Features
                .AsNoTracking()
                .Include(feature => feature.FeatureWork)
                .Where(feature => featureIds.Contains(feature.Id))
                .OrderBy(feature => feature.Id)
                .ToListAsync();
        }
    }
}
