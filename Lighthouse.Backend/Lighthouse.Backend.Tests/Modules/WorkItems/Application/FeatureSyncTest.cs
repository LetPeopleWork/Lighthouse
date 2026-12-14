using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A Portfolio's Feature refresh compares each Feature's blocked verdict before and after it is stored, publishes the
    /// edge, closes the spells of Features that left the query, and saves twice: once to give new Features their ids, once
    /// for what the second pass wrote.
    /// </summary>
    [TestFixture]
    public class FeatureSyncTest
    {
        private const string BlockedState = "Blocked";

        private Portfolio portfolio = null!;
        private Mock<IFeatureRepository> features = null!;
        private Mock<IFeatureStateTransitionRepository> transitions = null!;
        private Mock<IFeatureBlockedTransitionRepository> spells = null!;
        private Mock<IDomainEventDispatcher> dispatcher = null!;
        private Mock<IFeatureSource> tracker = null!;
        private Dictionary<string, Feature> stored = null!;

        [SetUp]
        public void SetUp()
        {
            portfolio = new Portfolio { Id = 7, Name = "Release 1" };
            portfolio.WorkItemTypes.Add("Feature");
            portfolio.StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            stored = [];
            features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.EveryFeatureOfPortfolio(It.IsAny<int>())).Returns(() => [.. stored.Values]);
            features.Setup(repository => repository.EveryFeatureClaimedBy(It.IsAny<int>())).Returns(() => [.. stored.Values]);
            features.Setup(repository => repository.FeatureWithReferenceId(It.IsAny<string>()))
                .Returns((string referenceId) => stored.GetValueOrDefault(referenceId));
            transitions = new Mock<IFeatureStateTransitionRepository>();
            transitions.Setup(repository => repository.TransitionsOfFeatures(It.IsAny<IReadOnlyCollection<int>>())).Returns([]);
            spells = new Mock<IFeatureBlockedTransitionRepository>();
            spells.Setup(repository => repository.GetOpenSpellsForPortfolio(It.IsAny<int>())).Returns([]);
            dispatcher = new Mock<IDomainEventDispatcher>();
            tracker = new Mock<IWorkTrackingConnector>().As<IFeatureSource>();
        }

        [Test]
        public async Task A_stored_Feature_that_became_blocked_publishes_FeatureBlocked_and_the_refresh_saves_twice()
        {
            Holds(AFeature("F-1", "Doing"));
            TrackerAnswers(AFeature("F-1", BlockedState));

            await Refresh();

            dispatcher.Verify(d => d.PublishAsync(new FeatureBlocked(1, 7, BlockedState, LevelId.Portfolio), It.IsAny<CancellationToken>()), Times.Once);
            features.Verify(repository => repository.Save(), Times.Exactly(2),
                "Once so the Features have ids for their transitions, once for what the second pass wrote.");
            transitions.Verify(repository => repository.Save(), Times.Once);
        }

        [Test]
        public async Task A_stored_Feature_that_is_no_longer_blocked_publishes_FeatureUnblocked()
        {
            Holds(AFeature("F-1", BlockedState));
            TrackerAnswers(AFeature("F-1", "Doing"));

            await Refresh();

            dispatcher.Verify(d => d.PublishAsync(new FeatureUnblocked(1, 7), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task A_parent_Feature_the_query_returns_raises_no_blocked_event()
        {
            var parent = AFeature("F-1", "Doing");
            parent.IsParentFeature = true;
            Holds(parent);
            TrackerAnswers(AFeature("F-1", BlockedState));

            await Refresh();

            dispatcher.Verify(d => d.PublishAsync(It.IsAny<FeatureBlocked>(), It.IsAny<CancellationToken>()), Times.Never,
                "Parent Features keep no blocked spells.");
        }

        [Test]
        public async Task A_Feature_that_left_the_query_has_its_open_spell_closed()
        {
            Holds(AFeature("F-1", "Doing"));
            TrackerAnswers(AFeature("F-1", "Doing"));
            spells.Setup(repository => repository.GetOpenSpellsForPortfolio(7))
                .Returns(new Dictionary<int, FeatureBlockedTransition> { [99] = new() });

            await Refresh();

            dispatcher.Verify(d => d.PublishAsync(new FeatureUnblocked(99, 7), It.IsAny<CancellationToken>()), Times.Once);
        }

        private void Holds(Feature feature)
        {
            feature.Id = stored.Count + 1;
            feature.IsHeldBy(portfolio);
            stored[feature.ReferenceId] = feature;
        }

        private void TrackerAnswers(params Feature[] answer)
            => tracker.Setup(source => source.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. answer]);

        private static Feature AFeature(string referenceId, string state) => new() { ReferenceId = referenceId, Name = referenceId, State = state };

        private Task<(SyncOutcome Outcome, HashSet<string> Downloaded, IReadOnlyList<Feature> Held)> Refresh()
        {
            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(f => f.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns((IWorkTrackingConnector)tracker.Object);
            var download = new FeatureDownload(
                Mock.Of<ILogger<FeatureDownload>>(),
                new UpdateCancellationContext(),
                factory.Object,
                new ParentPlacementPolicy(Mock.Of<ILogger<ParentPlacementPolicy>>(), features.Object),
                new RefreshFindingsReporter(Mock.Of<ILogger<RefreshFindingsReporter>>()));
            var blocked = new Mock<IBlockedItemService>();
            blocked.Setup(service => service.IsBlocked(It.IsAny<Feature>(), It.IsAny<Portfolio>()))
                .Returns((Feature feature, Portfolio _) => feature.State == BlockedState);

            return new FeatureSync(
                features.Object,
                new UpperUnitHolding(features.Object, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<IItemHolders>(holders => holders.TakeIfUnheld(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()) == Task.FromResult(true))),
                download,
                new FeatureTransitionWriter(transitions.Object),
                new FeatureBlockedEvents(blocked.Object, spells.Object, dispatcher.Object),
                new StoredFeatureUpdate(Mock.Of<ILogger<StoredFeatureUpdate>>(), features.Object, new DependencyReconciler()))
                .RefreshFeatures(portfolio.OnItsConnection(), false);
        }
    }
}
