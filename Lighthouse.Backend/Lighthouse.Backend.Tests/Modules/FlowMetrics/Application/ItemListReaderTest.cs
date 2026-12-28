using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    public class ItemListReaderTest
    {
        private static readonly DateTime Entered = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime PastDay = new(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void A_leaf_units_item_is_aged_and_judged_to_the_asked_day_and_blocked_as_it_was_read()
        {
            var leafUnit = new Team { Id = 1, StalenessThresholdDays = 5 };
            var item = new WorkItem { Id = 5, State = "Active", StateCategory = StateCategories.Done, StartedDate = Entered, CurrentStateEnteredAt = Entered };

            var row = RowInProgressOn(leafUnit.OnAConnectionWithoutDefaults(), leafUnit, new BlockedItemReading(item, true, Entered), Mock.Of<IUpperUnitItems>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.WorkItemAge, Is.EqualTo(10), "The age counts to the asked day, whatever the item's state is today.");
                Assert.That((row.IsBlocked, row.BlockedSince), Is.EqualTo((true, (DateTime?)Entered)));
                Assert.That(row.State, Is.EqualTo("Active"));
            }
        }

        [Test]
        public void An_upper_units_item_is_judged_on_the_state_it_held_on_the_asked_day()
        {
            var upperUnit = new Portfolio { Id = 2, StalenessThresholdDays = 5 };
            var feature = new Feature { Id = 7, State = "Closed", StateCategory = StateCategories.Done, StartedDate = Entered };
            var upperUnitItems = new Mock<IUpperUnitItems>();
            upperUnitItems.Setup(items => items.StatesOn(PastDay, upperUnit, It.IsAny<IReadOnlyCollection<Feature>>()))
                .Returns(new Dictionary<int, StateAsOf> { [7] = new("Active", StateCategories.Doing, Entered) });

            var row = RowInProgressOn(upperUnit.OnAConnectionWithoutDefaults(), upperUnit, new BlockedItemReading(feature, false, null), upperUnitItems.Object);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.State, Is.EqualTo("Active"));
                Assert.That(row.Staleness?.Reasons, Is.EqualTo(new[] { new StaleReason(StaleReasonKind.TimeInState, 10, "Active") }));
            }
        }

        [Test]
        public void An_upper_units_blocked_item_is_judged_by_the_blocked_threshold_of_that_unit()
        {
            var upperUnit = new Portfolio { Id = 2, StalenessThresholdDays = 30, BlockedStalenessThresholdDays = 3 };
            var feature = new Feature { Id = 7, State = "Active", StateCategory = StateCategories.Doing, StartedDate = Entered };

            var row = RowInProgressOn(upperUnit.OnAConnectionWithoutDefaults(), upperUnit, new BlockedItemReading(feature, true, Entered), Mock.Of<IUpperUnitItems>(items => items.StatesOn(PastDay, upperUnit, It.IsAny<IReadOnlyCollection<Feature>>()) == new Dictionary<int, StateAsOf>()));

            Assert.That(row.Staleness?.Reasons, Is.EqualTo(new[] { new StaleReason(StaleReasonKind.BlockedDuration, 10, null) }));
        }

        private static FlowItem RowInProgressOn(UnitOnItsConnection unit, Unit asked, BlockedItemReading reading, IUpperUnitItems upperUnitItems)
        {
            var blockedHistory = new Mock<IBlockedHistoryQuery>();
            blockedHistory.Setup(history => history.InProgressAsOf(asked, PastDay)).Returns([reading]);
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 3, 30, 9, 0, 0, TimeSpan.Zero));
            var reader = new ItemListReader(new FlowItemReader(Mock.Of<IBlockedItemService>(), clock), blockedHistory.Object, upperUnitItems);

            return reader.InProgressOn(unit, PastDay).Single().Row;
        }
    }
}
