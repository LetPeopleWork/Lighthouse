using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A Portfolio forecast asks the repository only for the Features of the Portfolio's Teams, so the
    /// database does the filtering. This double answers that question the way the database would, from the
    /// Features it is given, so a test still sees a Feature of another Team left out.
    /// </summary>
    public static class FeatureRepositoryDoubles
    {
        public static void Holds(this Mock<IFeatureRepository> repository, IEnumerable<Feature> features)
        {
            var held = features.ToList();

            repository
                .Setup(r => r.FeaturesWorkedOnBy(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> teamIds) => held.Where(feature => feature.FeatureWork.Any(work => teamIds.Contains(work.TeamId))).ToList());
            repository
                .Setup(r => r.EveryFeatureOfPortfolio(It.IsAny<int>()))
                .Returns(() => held);
            repository
                .Setup(r => r.EveryFeatureClaimedBy(It.IsAny<int>()))
                .Returns(() => held);
            repository
                .Setup(r => r.FeaturesOfPortfolio(It.IsAny<int>()))
                .Returns(() => held);
            repository
                .Setup(r => r.FeaturesWithIds(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> featureIds) => held.Where(feature => featureIds.Contains(feature.Id)).ToList());
            repository
                .Setup(r => r.FeaturesWithReferenceIds(It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((IReadOnlyCollection<string> referenceIds) => held.Where(feature => referenceIds.Contains(feature.ReferenceId)).ToList());
            repository
                .Setup(r => r.FeaturesWithRealWorkForTeam(It.IsAny<int>(), It.IsAny<StateCategories?>()))
                .Returns((int teamId, StateCategories? onlyIn) => held.Where(feature =>
                    (onlyIn == null || feature.StateCategory == onlyIn) &&
                    !feature.IsUsingDefaultFeatureSize &&
                    feature.FeatureWork.Any(work => work.TeamId == teamId && work.TotalWorkItems > 0)).ToList());
        }

        /// <summary>
        /// Answers every read of a Portfolio's Features the way the database would, from the Features the
        /// test holds at the moment of the read. The list is asked for on each call, so a test may assign or
        /// add to it after the set-up and the next read still sees it.
        /// </summary>
        public static void AnswersPortfolioReadsFrom(this Mock<IFeatureRepository> repository, Func<IEnumerable<Feature>> features)
        {
            repository
                .Setup(r => r.DoneFeaturesOfPortfolio(It.IsAny<int>()))
                .Returns((int portfolioId) => OfPortfolio(features(), portfolioId)
                    .Where(f => f.StateCategory == StateCategories.Done).ToList());
            repository
                .Setup(r => r.DoingOrDoneFeaturesOfPortfolio(It.IsAny<int>()))
                .Returns((int portfolioId) => OfPortfolio(features(), portfolioId)
                    .Where(f => f.StateCategory == StateCategories.Doing || f.StateCategory == StateCategories.Done).ToList());
            repository
                .Setup(r => r.ToDoOrDoingFeaturesOfPortfolio(It.IsAny<int>()))
                .Returns((int portfolioId) => OfPortfolio(features(), portfolioId)
                    .Where(f => f.StateCategory == StateCategories.ToDo || f.StateCategory == StateCategories.Doing).ToList());
            repository
                .Setup(r => r.ToDoDoingOrDoneFeaturesOfPortfolio(It.IsAny<int>()))
                .Returns((int portfolioId) => OfPortfolio(features(), portfolioId)
                    .Where(f => f.StateCategory == StateCategories.Done || f.StateCategory == StateCategories.ToDo || f.StateCategory == StateCategories.Doing).ToList());
            repository
                .Setup(r => r.EveryFeatureOfPortfolio(It.IsAny<int>()))
                .Returns((int portfolioId) => OfPortfolio(features(), portfolioId).ToList());
            repository
                .Setup(r => r.EveryFeatureClaimedBy(It.IsAny<int>()))
                .Returns((int portfolioId) => OfPortfolio(features(), portfolioId).ToList());
        }

        /// <summary>
        /// A refresh reads back the Features it just added, by the Portfolios they name; this double answers
        /// that read from the Features the refresh handed to <c>Add</c>.
        /// </summary>
        public static void HoldsWhatTheRefreshAdds(this Mock<IFeatureRepository> repository)
        {
            repository
                .Setup(r => r.EveryFeatureOfPortfolio(It.IsAny<int>()))
                .Returns((int portfolioId) => repository.TheFeaturesAddedFor(portfolioId));
            repository
                .Setup(r => r.EveryFeatureClaimedBy(It.IsAny<int>()))
                .Returns((int portfolioId) => repository.TheFeaturesAddedFor(portfolioId));
        }

        /// <summary>The Features the refresh added or found by reference, that now name the Portfolio, the latest per reference.</summary>
        public static IReadOnlyList<Feature> TheFeaturesAddedFor(this Mock<IFeatureRepository> repository, int portfolioId)
            => [.. repository.Invocations
                .Select(invocation => invocation.Method.Name switch
                {
                    nameof(IFeatureRepository.Add) => invocation.Arguments[0] as Feature,
                    nameof(IFeatureRepository.FeatureWithReferenceId) => invocation.ReturnValue as Feature,
                    _ => null,
                })
                .OfType<Feature>()
                .Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))
                .GroupBy(feature => feature.ReferenceId)
                .Select(sameReference => sameReference.Last())];

        public static void AnswersTransitionReadsFrom(this Mock<IFeatureStateTransitionRepository> repository, IEnumerable<FeatureStateTransition> transitions)
        {
            repository
                .Setup(r => r.TransitionsOfFeatures(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> featureIds) => transitions.Where(t => featureIds.Contains(t.FeatureId)).ToList());
        }

        private static IEnumerable<Feature> OfPortfolio(IEnumerable<Feature> features, int portfolioId)
            => features.Where(f => f.UpperUnits.Any(p => p.Id == portfolioId));
    }
}
