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

            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            return await context.Features
                .AsNoTracking()
                .Include(feature => feature.FeatureWork)
                .Include(feature => feature.UpperUnits)
                .Where(feature => featureIds.Contains(feature.Id))
                .OrderBy(feature => feature.Id)
                .ReadWholeAsync();
#pragma warning restore S8733
        }

        public async Task<IReadOnlyDictionary<int, IReadOnlyList<Feature>>> ChildrenOf(IReadOnlyCollection<int> itemIds)
        {
            var answer = itemIds.Distinct().ToDictionary(id => id, _ => (IReadOnlyList<Feature>)[]);
            if (answer.Count == 0)
            {
                return answer;
            }

            var parents = await context.Features
                .AsNoTracking()
                .Where(feature => answer.Keys.Contains(feature.Id))
                .Select(feature => new { feature.Id, feature.ReferenceId })
                .ToListAsync();
            var references = parents.Select(parent => parent.ReferenceId).Where(reference => reference != string.Empty).Distinct().ToList();
            if (references.Count == 0)
            {
                return answer;
            }

            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            var children = await context.Features
                .AsNoTracking()
                .Include(feature => feature.FeatureWork)
                .Include(feature => feature.UpperUnits)
                .Where(feature => references.Contains(feature.ParentReferenceId))
                .OrderBy(feature => feature.Id)
                .ReadWholeAsync();
#pragma warning restore S8733

            foreach (var parent in parents)
            {
                answer[parent.Id] = [.. children.Where(child => child.ParentReferenceId == parent.ReferenceId && child.Id != parent.Id)];
            }

            return answer;
        }

        public IReadOnlyCollection<int> GetPortfolioIdsForTeam(int teamId)
        {
            return GetPortfolioIdsForTeams([teamId]);
        }

        public IReadOnlyCollection<int> TeamIdsOf(int portfolioId)
        {
            return context.Features
                .Where(feature => feature.UpperUnits.Any(portfolio => portfolio.Id == portfolioId))
                .SelectMany(feature => feature.FeatureWork)
                .Select(work => work.TeamId)
                .Distinct()
                .ToList();
        }

        public IReadOnlyCollection<int> GetPortfolioIdsForTeams(IReadOnlyCollection<int> teamIds)
        {
            return context.Features
                .Where(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId)))
                .SelectMany(feature => feature.UpperUnits)
                .Select(portfolio => portfolio.Id)
                .Distinct()
                .ToList();
        }
    }
}
