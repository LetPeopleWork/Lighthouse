using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// The product's reader over Features a test arranged in memory. Which of them are the children of an item is the
    /// Feature's own rule, so a test cannot arrange children the product would not count.
    /// </summary>
    public sealed class FeaturesHeldInMemory(Func<IEnumerable<Feature>> source) : IFeatureWorkReader
    {
        public Task<IReadOnlyList<Feature>> FeaturesWithTheirWork(IReadOnlyCollection<int> featureIds)
            => Task.FromResult<IReadOnlyList<Feature>>(
                [.. source().Where(feature => featureIds.Contains(feature.Id)).DistinctBy(feature => feature.Id).OrderBy(feature => feature.Id)]);

        public Task<IReadOnlyDictionary<int, IReadOnlyList<Feature>>> ChildrenOf(IReadOnlyCollection<int> itemIds, StructureRead structure)
            => Task.FromResult<IReadOnlyDictionary<int, IReadOnlyList<Feature>>>(itemIds.Distinct().ToDictionary(id => id, id => ChildrenOf(id, structure)));

        public IReadOnlyCollection<int> GetPortfolioIdsForTeam(int teamId) => GetPortfolioIdsForTeams([teamId]);

        public IReadOnlyCollection<int> TeamIdsOf(int portfolioId)
            => [.. source().Where(feature => feature.UpperUnits.Any(portfolio => portfolio.Id == portfolioId))
                .SelectMany(feature => feature.FeatureWork).Select(work => work.TeamId).Distinct()];

        public IReadOnlyCollection<int> GetPortfolioIdsForTeams(IReadOnlyCollection<int> teamIds)
            => [.. source().Where(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId)))
                .SelectMany(feature => feature.UpperUnits).Select(portfolio => portfolio.Id).Distinct()];

        private IReadOnlyList<Feature> ChildrenOf(int itemId, StructureRead structure)
        {
            var parent = source().FirstOrDefault(feature => feature.Id == itemId);

            return parent is null
                ? []
                : [.. source()
                    .Where(child => child.Id != itemId && child.HasParentIn([parent.ReferenceId]) && child.IsDirectlyBelow(parent.LevelsOfItsUnits(), structure.LevelAbove))
                    .DistinctBy(child => child.Id)
                    .OrderBy(child => child.Id)];
        }
    }
}
