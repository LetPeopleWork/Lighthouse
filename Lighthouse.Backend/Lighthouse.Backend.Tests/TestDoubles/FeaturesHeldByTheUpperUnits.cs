using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers the list reads from the Features a test arranged on its upper units, so a controller test names
    /// its Features where it builds the upper unit and the reader finds them there.
    /// </summary>
    public sealed class FeaturesHeldByTheUpperUnits(Func<int, IEnumerable<Feature>> featuresOf) : IFeatureListReader
    {
        public IReadOnlyList<Feature> FeaturesOfUpperUnit(int upperUnitId) => [.. featuresOf(upperUnitId)];

        public IReadOnlyList<Feature> FeaturesOfUpperUnitWithoutTheirUpperUnits(int upperUnitId) => FeaturesOfUpperUnit(upperUnitId);

        /// <summary>
        /// The same Features for a reader that asks for the tracked read. A read by id finds none: a test that picks
        /// Features by id arranges that read itself.
        /// </summary>
        public IFeatureRepository AsTrackedRepository()
        {
            var repository = new Mock<IFeatureRepository>();
            repository.Setup(r => r.EveryFeatureOfPortfolio(It.IsAny<int>())).Returns((int upperUnitId) => FeaturesOfUpperUnit(upperUnitId));
            repository.Setup(r => r.EveryFeatureClaimedBy(It.IsAny<int>())).Returns((int upperUnitId) => FeaturesOfUpperUnit(upperUnitId));
            repository.Setup(r => r.FeaturesWithIds(It.IsAny<IReadOnlyCollection<int>>())).Returns([]);
            return repository.Object;
        }

        public IReadOnlyDictionary<int, IReadOnlyList<Feature>> FeaturesOfUpperUnits(IReadOnlyCollection<int> upperUnitIds)
            => upperUnitIds.Distinct().ToDictionary(id => id, FeaturesOfUpperUnit);

        public IReadOnlyList<Feature> FeaturesOfLeafUnit(int leafUnitId) => throw new NotSupportedException();

        public IReadOnlyDictionary<string, int> ClaimedButHeldElsewhere(int upperUnitId) => new Dictionary<string, int>();

        public Task<IReadOnlyCollection<string>> ReferencesHeldOn(LevelId level, IReadOnlyCollection<string> references, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<string>>([]);

        public IReadOnlyList<Feature> WholeGraphWithoutHistograms() => throw new NotSupportedException();

        public IReadOnlyList<FeatureParent> ParentsOf(IReadOnlyCollection<string> referenceIds) => throw new NotSupportedException();
    }
}
