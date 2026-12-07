using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers the list reads from the Features a test arranged on its Portfolios, so a controller test names
    /// its Features where it builds the Portfolio and the reader finds them there.
    /// </summary>
    public sealed class FeaturesHeldByThePortfolios(Func<int, IEnumerable<Feature>> featuresOf) : IFeatureListReader
    {
        public IReadOnlyList<Feature> FeaturesOfPortfolio(int portfolioId) => [.. featuresOf(portfolioId)];

        public IReadOnlyDictionary<int, IReadOnlyList<Feature>> FeaturesOfPortfolios(IReadOnlyCollection<int> portfolioIds)
            => portfolioIds.Distinct().ToDictionary(id => id, FeaturesOfPortfolio);

        public IReadOnlyList<Feature> FeaturesOfTeam(int teamId) => throw new NotSupportedException();

        public IReadOnlyList<Feature> WholeGraphWithoutHistograms() => throw new NotSupportedException();

        public IReadOnlyList<FeatureParent> ParentsOf(IReadOnlyCollection<string> referenceIds) => throw new NotSupportedException();
    }
}
