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

        public IReadOnlyCollection<int> GetPortfolioIdsForTeam(int teamId)
        {
            return GetPortfolioIdsForTeams([teamId]);
        }

        public IReadOnlyCollection<int> TeamIdsOf(int portfolioId)
        {
            return context.Features
                .Where(feature => feature.Portfolios.Any(portfolio => portfolio.Id == portfolioId))
                .SelectMany(feature => feature.FeatureWork)
                .Select(work => work.TeamId)
                .Distinct()
                .ToList();
        }

        public IReadOnlyCollection<int> GetPortfolioIdsForTeams(IReadOnlyCollection<int> teamIds)
        {
            return context.Features
                .Where(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId)))
                .SelectMany(feature => feature.Portfolios)
                .Select(portfolio => portfolio.Id)
                .Distinct()
                .ToList();
        }
    }
}
