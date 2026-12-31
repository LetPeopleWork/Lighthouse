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
    /// The refresh of an upper unit compares whether each Feature it holds is blocked with the open blocked spells, publishes
    /// the difference, closes the spells of Features that left the query, and saves twice: once to give new Features their ids, once
    /// for what the second pass wrote.
    /// </summary>
    [TestFixture]
    public class FeatureSyncTest
    {
        private const string BlockedState = "Blocked";

        private static readonly DateTime LastChange = new(2026, 9, 1, 9, 0, 0, DateTimeKind.Utc);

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
            spells.Setup(repository => repository.GetOpenSpellsForPortfolio(7))
                .Returns(new Dictionary<int, FeatureBlockedTransition> { [1] = new() });

            await Refresh();

            dispatcher.Verify(d => d.PublishAsync(new FeatureUnblocked(1, 7), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task A_blocked_Feature_without_a_spell_is_reached_by_a_refresh_that_downloads_nothing()
        {
            var quiet = AFeature("F-1", BlockedState);
            quiet.LastChangedRemote = LastChange;
            Holds(quiet);
            var incremental = tracker.As<IIncrementalSource>();
            incremental.Setup(source => source.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);
            incremental.Setup(source => source.SweepFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp("F-1", LastChange)]);

            var refreshed = await Refresh();

            using (Assert.EnterMultipleScope())
            {
                Assert.That((refreshed.Outcome.Mode, refreshed.Outcome.RecordsFetched), Is.EqualTo((SyncMode.Delta, 0)), "The refresh must download nothing, or this proves nothing.");
                dispatcher.Verify(d => d.PublishAsync(new FeatureBlocked(1, 7, BlockedState, LevelId.Portfolio), It.IsAny<CancellationToken>()), Times.Once);
            }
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

        [Test]
        public async Task A_blocked_Feature_that_another_unit_holds_gets_no_spell_in_a_unit_whose_query_returns_it_too()
        {
            Holds(AFeature("F-1", BlockedState));
            Holds(AFeature("F-2", BlockedState).IsHeldNowBy(new Portfolio { Id = 8, Name = "Release 2" }));
            TrackerAnswers(AFeature("F-1", BlockedState), AFeature("F-2", BlockedState));

            await Refresh();

            dispatcher.Verify(d => d.PublishAsync(It.IsAny<FeatureBlocked>(), It.IsAny<CancellationToken>()), Times.Once);
            dispatcher.Verify(d => d.PublishAsync(It.Is<FeatureBlocked>(blocked => blocked.FeatureId == 1), It.IsAny<CancellationToken>()), Times.Once);
        }

        private void Holds(Feature feature)
        {
            feature.Id = stored.Count + 1;
            feature.IsHeldBy(portfolio);
            stored[feature.ReferenceId] = feature;
        }

        private IItemHolders HoldersOfTheStoredFeatures()
        {
            var holders = new Mock<IItemHolders>();
            holders.Setup(store => store.TakeIfUnheld(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int item, int unit, CancellationToken _) => !stored.Values.Any(feature => feature.Id == item && feature.IsHeldByAnotherUpperUnitThan(unit)));
            return holders.Object;
        }

        private void TrackerAnswers(params Feature[] answer)
            => tracker.Setup(source => source.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. answer]);

        private static Feature AFeature(string referenceId, string state) => new() { ReferenceId = referenceId, Name = referenceId, State = state };

        private Task<(SyncOutcome Outcome, IReadOnlyList<Feature> Held)> Refresh()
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
                new UpperUnitHolding(features.Object, FeatureOrderingTestHelper.FollowingTheTracker(), HoldersOfTheStoredFeatures()),
                download,
                new FeatureTransitionWriter(transitions.Object),
                new FeatureBlockedEvents(blocked.Object, spells.Object, dispatcher.Object),
                new StoredFeatureUpdate(Mock.Of<ILogger<StoredFeatureUpdate>>(), features.Object, new DependencyReconciler()))
                .RefreshFeatures(portfolio.OnItsConnection(), false);
        }
    }
}
