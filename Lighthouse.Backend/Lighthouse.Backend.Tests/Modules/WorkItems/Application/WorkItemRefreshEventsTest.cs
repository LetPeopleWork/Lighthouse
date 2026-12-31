using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// After a refresh of a leaf unit an item has an open blocked spell exactly while it is blocked, and an item in progress
    /// is announced stale once, counted from its state or, while blocked, from its open spell. An item that cannot be stale
    /// is never judged blocked just to find that out.
    /// </summary>
    [TestFixture]
    public class WorkItemRefreshEventsTest
    {
        private const string BlockedState = "Blocked";

        private const string Doing = "Doing";

        private static readonly DateTime Now = new(2026, 3, 30, 9, 0, 0, DateTimeKind.Utc);

        private readonly Team leafUnit = new() { Id = 3, Name = "Atlantic" };
        private Dictionary<int, WorkItemBlockedTransition> openSpells = null!;
        private Mock<IBlockedItemService> blocked = null!;
        private WorkItemRefreshEvents subject = null!;

        [SetUp]
        public void SetUp()
        {
            (leafUnit.StalenessThresholdDays, leafUnit.BlockedStalenessThresholdDays) = (5, 3);
            openSpells = [];
            blocked = new Mock<IBlockedItemService>();
            blocked.Setup(service => service.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>()))
                .Returns((WorkItem item, Team _) => item.State == BlockedState);
            subject = new WorkItemRefreshEvents(
                blocked.Object,
                Mock.Of<IWorkItemBlockedTransitionRepository>(repository => repository.GetOpenSpellsOfLeafUnit(3) == openSpells),
                new FakeLighthouseClock(new DateTimeOffset(Now)),
                Mock.Of<IDomainEventDispatcher>());
        }

        [TestCase(BlockedState, StateCategories.Doing, true)]
        [TestCase(BlockedState, StateCategories.Done, false)]
        [TestCase(Doing, StateCategories.Doing, false)]
        public void An_item_whose_open_spell_already_says_what_it_is_now_raises_nothing(string state, StateCategories category, bool hasOpenSpell)
        {
            GivenAnOpenSpell(hasOpenSpell);

            Assert.That(subject.CollectBlockedEvents(leafUnit, [AnItem(state, category)]), Is.Empty);
        }

        [TestCase(StateCategories.ToDo)]
        [TestCase(StateCategories.Doing)]
        public void A_blocked_item_without_an_open_spell_raises_WorkItemBlocked_with_its_state(StateCategories category)
        {
            Assert.That(subject.CollectBlockedEvents(leafUnit, [AnItem(BlockedState, category)]), Is.EqualTo(new IDomainEvent[] { new WorkItemBlocked(1, BlockedState) }));
        }

        [TestCase(Doing, StateCategories.Doing)]
        [TestCase(BlockedState, StateCategories.Done)]
        public void An_item_no_longer_blocked_or_finished_with_an_open_spell_raises_WorkItemUnblocked(string state, StateCategories category)
        {
            GivenAnOpenSpell();

            Assert.That(subject.CollectBlockedEvents(leafUnit, [AnItem(state, category)]), Is.EqualTo(new IDomainEvent[] { new WorkItemUnblocked(1) }));
        }

        [TestCase(5, false)]
        [TestCase(6, true)]
        public void An_item_that_is_not_blocked_is_announced_stale_past_the_threshold_for_its_state(int daysInState, bool announced)
        {
            GivenAnOpenSpell(daysBlocked: 30);

            var events = subject.CollectStalenessEvents(leafUnit, [AnItem(Doing, StateCategories.Doing, daysInState)]);

            Assert.That(events, Is.EqualTo(announced ? new IDomainEvent[] { new WorkItemBecameStale(1, 5) } : []), "A spell left open by an item that is no longer blocked does not count.");
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        public void A_blocked_item_is_announced_stale_at_the_blocked_threshold_counted_from_its_open_spell(int daysBlocked, bool announced)
        {
            GivenAnOpenSpell(daysBlocked: daysBlocked);

            var events = subject.CollectStalenessEvents(leafUnit, [AnItem(BlockedState, StateCategories.Doing, daysInState: 30)]);

            Assert.That(events, Is.EqualTo(announced ? new IDomainEvent[] { new WorkItemBecameStale(1, 3) } : []));
        }

        [Test]
        public void A_blocked_item_is_judged_by_its_open_spell_also_when_nobody_knows_when_it_entered_its_state()
        {
            GivenAnOpenSpell(daysBlocked: 3);

            Assert.That(subject.CollectStalenessEvents(leafUnit, [AnItem(BlockedState, StateCategories.Doing)]), Is.EqualTo(new IDomainEvent[] { new WorkItemBecameStale(1, 3) }));
        }

        [Test]
        public void No_item_is_announced_stale_while_both_thresholds_are_off()
        {
            (leafUnit.StalenessThresholdDays, leafUnit.BlockedStalenessThresholdDays) = (0, 0);
            GivenAnOpenSpell(daysBlocked: 30);

            Assert.That(subject.CollectStalenessEvents(leafUnit, [AnItem(BlockedState, StateCategories.Doing, 30), AnItem(Doing, StateCategories.Doing, 30, id: 2)]), Is.Empty);
        }

        [Test]
        public void An_item_that_is_still_stale_is_not_announced_again()
        {
            var item = AnItem(Doing, StateCategories.Doing, 6);
            subject.CollectStalenessEvents(leafUnit, [item]);

            Assert.That(subject.CollectStalenessEvents(leafUnit, [item]), Is.Empty);
        }

        [Test]
        public void An_item_that_is_not_in_progress_is_not_judged_blocked_for_staleness()
        {
            var item = AnItem("To Do", StateCategories.ToDo, daysInState: 60);

            var events = subject.CollectStalenessEvents(leafUnit, [item]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(events, Is.Empty);
                blocked.Verify(service => service.IsBlocked(item, leafUnit), Times.Never, "An item with nothing to judge never pays for a blocked evaluation.");
            }
        }

        [Test]
        public void An_item_in_progress_with_no_known_start_of_its_state_or_a_block_is_not_judged_blocked_for_staleness()
        {
            var item = AnItem(Doing, StateCategories.Doing);

            subject.CollectStalenessEvents(leafUnit, [item]);

            blocked.Verify(service => service.IsBlocked(item, leafUnit), Times.Never);
        }

        private void GivenAnOpenSpell(bool isOpen = true, int daysBlocked = 1)
        {
            if (isOpen)
            {
                openSpells[1] = new WorkItemBlockedTransition { WorkItemId = 1, EnteredAt = Now.AddDays(1 - daysBlocked) };
            }
        }

        private static WorkItem AnItem(string state, StateCategories category, int? daysInState = null, int id = 1)
            => new() { Id = id, ReferenceId = $"W-{id}", State = state, StateCategory = category, CurrentStateEnteredAt = daysInState is { } days ? Now.AddDays(1 - days) : null };
    }
}
