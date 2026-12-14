using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A Feature that becomes blocked or unblocked during a refresh raises one event for its Portfolio, a Feature seen for
    /// the first time raises none, and a Feature that left the Portfolio's query closes the spell it still had open.
    /// </summary>
    [TestFixture]
    public class FeatureBlockedEventsTest
    {
        private const string BlockedState = "Blocked";

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private readonly Portfolio portfolio = AnUpperUnitOn(Programs);
        private Mock<IFeatureBlockedTransitionRepository> spells = null!;
        private Mock<IDomainEventDispatcher> dispatcher = null!;
        private FeatureBlockedEvents subject = null!;

        [SetUp]
        public void SetUp()
        {
            var blocked = new Mock<IBlockedItemService>();
            blocked.Setup(service => service.IsBlocked(It.IsAny<Feature>(), It.IsAny<Portfolio>()))
                .Returns((Feature feature, Portfolio _) => feature.State == BlockedState);
            spells = new Mock<IFeatureBlockedTransitionRepository>();
            dispatcher = new Mock<IDomainEventDispatcher>();
            subject = new FeatureBlockedEvents(blocked.Object, spells.Object, dispatcher.Object);
        }

        [Test]
        public void A_Feature_seen_for_the_first_time_already_blocked_raises_nothing()
        {
            var events = subject.CollectFeatureBlockedEvents(portfolio, new FeatureBlockedEvents.SyncedFeature(AFeature(1, BlockedState), false, false));

            Assert.That(events, Is.Empty, "Without an earlier reading there is no moment the Feature became blocked.");
        }

        [Test]
        public void A_Feature_that_became_blocked_raises_FeatureBlocked_with_its_state_and_the_level_of_its_upper_unit()
        {
            var events = subject.CollectFeatureBlockedEvents(portfolio, new FeatureBlockedEvents.SyncedFeature(AFeature(1, BlockedState), true, false));

            Assert.That(events, Is.EqualTo(new[] { new FeatureBlocked(1, 7, BlockedState, Programs) }));
        }

        [Test]
        public void A_Feature_that_is_no_longer_blocked_raises_FeatureUnblocked()
        {
            var events = subject.CollectFeatureBlockedEvents(portfolio, new FeatureBlockedEvents.SyncedFeature(AFeature(1, "Doing"), true, true));

            Assert.That(events, Is.EqualTo(new[] { new FeatureUnblocked(1, 7) }));
        }

        [TestCase(BlockedState, true)]
        [TestCase("Doing", false)]
        public void A_Feature_whose_blocked_verdict_did_not_change_raises_nothing(string stateNow, bool wasBlocked)
        {
            var events = subject.CollectFeatureBlockedEvents(portfolio, new FeatureBlockedEvents.SyncedFeature(AFeature(1, stateNow), true, wasBlocked));

            Assert.That(events, Is.Empty);
        }

        [Test]
        public async Task A_Feature_that_left_the_query_has_its_open_spell_closed_and_one_still_returned_keeps_it()
        {
            spells.Setup(repository => repository.GetOpenSpellsForPortfolio(7))
                .Returns(new Dictionary<int, FeatureBlockedTransition> { [1] = new(), [2] = new() });

            await subject.SweepDepartedFeatureSpells(portfolio, [AFeature(1, BlockedState)]);

            dispatcher.Verify(d => d.PublishAsync(new FeatureUnblocked(2, 7), It.IsAny<CancellationToken>()), Times.Once);
            dispatcher.Verify(d => d.PublishAsync(It.Is<FeatureUnblocked>(e => e.FeatureId == 1), It.IsAny<CancellationToken>()), Times.Never,
                "Feature 1 is still in the query, so its spell stays open.");
        }

        [Test]
        public async Task A_refresh_that_returned_no_Feature_closes_no_spell()
        {
            spells.Setup(repository => repository.GetOpenSpellsForPortfolio(7))
                .Returns(new Dictionary<int, FeatureBlockedTransition> { [2] = new() });

            await subject.SweepDepartedFeatureSpells(portfolio, []);

            dispatcher.Verify(d => d.PublishAsync(It.IsAny<FeatureUnblocked>(), It.IsAny<CancellationToken>()), Times.Never,
                "An empty answer is more likely a failed read than a Portfolio that lost every Feature.");
        }

        [Test]
        public async Task Both_kinds_of_event_are_published()
        {
            await subject.PublishDomainEvents([new FeatureBlocked(1, 7, BlockedState, Programs), new FeatureUnblocked(2, 7)]);

            dispatcher.Verify(d => d.PublishAsync(new FeatureBlocked(1, 7, BlockedState, Programs), It.IsAny<CancellationToken>()), Times.Once);
            dispatcher.Verify(d => d.PublishAsync(new FeatureUnblocked(2, 7), It.IsAny<CancellationToken>()), Times.Once);
        }

        private static Feature AFeature(int id, string state) => new() { Id = id, ReferenceId = $"F-{id}", State = state };
    
        private static Portfolio AnUpperUnitOn(LevelId level)
        {
            var upperUnit = new Portfolio { Id = 7, Name = "Release 1" };
            upperUnit.PlaceOnUpperLevel(level);
            return upperUnit;
        }
    }
}
