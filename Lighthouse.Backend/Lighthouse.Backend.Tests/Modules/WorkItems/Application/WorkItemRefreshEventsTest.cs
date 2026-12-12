using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A Work Item whose blocked verdict did not change raises no blocked event, and an item that cannot be stale is never
    /// judged blocked just to find that out.
    /// </summary>
    [TestFixture]
    public class WorkItemRefreshEventsTest
    {
        private const string BlockedState = "Blocked";

        private readonly Team team = new() { Id = 3, Name = "Atlantic", StalenessThresholdDays = 5 };
        private Mock<IBlockedItemService> blocked = null!;
        private WorkItemRefreshEvents subject = null!;

        [SetUp]
        public void SetUp()
        {
            blocked = new Mock<IBlockedItemService>();
            blocked.Setup(service => service.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>()))
                .Returns((WorkItem item, Team _) => item.State == BlockedState);
            subject = new WorkItemRefreshEvents(
                blocked.Object,
                new FakeLighthouseClock(new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero)),
                Mock.Of<IDomainEventDispatcher>());
        }

        [TestCase(BlockedState, true)]
        [TestCase("Doing", false)]
        public void A_Work_Item_whose_blocked_verdict_did_not_change_raises_nothing(string stateNow, bool wasBlocked)
        {
            var item = new WorkItem { Id = 1, ReferenceId = "W-1", State = stateNow };

            var events = subject.CollectDomainEvents(team, new WorkItemRefreshEvents.SyncedItem(item, wasBlocked), []);

            Assert.That(events, Is.Empty);
        }

        [Test]
        public void A_Work_Item_that_is_not_in_progress_is_not_judged_blocked_for_staleness()
        {
            var item = new WorkItem { Id = 1, ReferenceId = "W-1", State = "To Do", StateCategory = StateCategories.ToDo, CurrentStateEnteredAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

            var events = subject.CollectStalenessEvents(team, [item]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(events, Is.Empty);
                blocked.Verify(service => service.IsBlocked(item, team), Times.Never, "An item with nothing to judge never pays for a blocked evaluation.");
            }
        }

        [Test]
        public void A_Work_Item_in_progress_with_no_known_start_is_not_judged_blocked_for_staleness()
        {
            var item = new WorkItem { Id = 1, ReferenceId = "W-1", State = "Doing", StateCategory = StateCategories.Doing };

            subject.CollectStalenessEvents(team, [item]);

            blocked.Verify(service => service.IsBlocked(item, team), Times.Never);
        }
    }
}
