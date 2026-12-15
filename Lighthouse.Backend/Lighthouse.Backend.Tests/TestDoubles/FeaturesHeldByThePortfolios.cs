using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers the list reads from the Features a test arranged on its Portfolios, so a controller test names
    /// its Features where it builds the Portfolio and the reader finds them there.
    /// </summary>
    public sealed class FeaturesHeldByThePortfolios(Func<int, IEnumerable<Feature>> featuresOf) : IFeatureListReader
    {
        public IReadOnlyList<Feature> FeaturesOfPortfolio(int portfolioId) => [.. featuresOf(portfolioId)];

        public IReadOnlyList<Feature> FeaturesOfPortfolioWithoutTheirPortfolios(int portfolioId) => FeaturesOfPortfolio(portfolioId);

        /// <summary>
        /// The same Features for a reader that asks for the tracked read. A read by id finds none: a test that picks
        /// Features by id arranges that read itself.
        /// </summary>
        public IFeatureRepository AsTrackedRepository()
        {
            var repository = new Mock<IFeatureRepository>();
            repository.Setup(r => r.EveryFeatureOfPortfolio(It.IsAny<int>())).Returns((int portfolioId) => FeaturesOfPortfolio(portfolioId));
            repository.Setup(r => r.EveryFeatureClaimedBy(It.IsAny<int>())).Returns((int portfolioId) => FeaturesOfPortfolio(portfolioId));
            repository.Setup(r => r.FeaturesWithIds(It.IsAny<IReadOnlyCollection<int>>())).Returns([]);
            return repository.Object;
        }

        public IReadOnlyDictionary<int, IReadOnlyList<Feature>> FeaturesOfPortfolios(IReadOnlyCollection<int> portfolioIds)
            => portfolioIds.Distinct().ToDictionary(id => id, FeaturesOfPortfolio);

        public IReadOnlyList<Feature> FeaturesOfTeam(int teamId) => throw new NotSupportedException();

        public IReadOnlyDictionary<string, int> ClaimedButHeldElsewhere(int upperUnitId) => new Dictionary<string, int>();

        public Task<IReadOnlyCollection<string>?> ReferencesHeldOnTheLevelAbove(int upperUnitId, IReadOnlyCollection<string> references, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<string>?>(null);

        public IReadOnlyList<Feature> WholeGraphWithoutHistograms() => throw new NotSupportedException();

        public IReadOnlyList<FeatureParent> ParentsOf(IReadOnlyCollection<string> referenceIds) => throw new NotSupportedException();
    }
}
