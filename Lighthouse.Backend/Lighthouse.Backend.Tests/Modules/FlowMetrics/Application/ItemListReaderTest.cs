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

        private static readonly NamedCycleTimeValue AnalysisToReady = new(7, 5, PastDay);

        [Test]
        public void A_leaf_units_item_is_aged_and_judged_to_the_asked_day_and_blocked_as_it_was_read()
        {
            var leafUnit = new Team { Id = 1, StalenessThresholdDays = 5 };
            var item = new WorkItem { Id = 5, State = "Active", StateCategory = StateCategories.Done, StartedDate = Entered, CurrentStateEnteredAt = Entered };

            var row = RowInProgressOn(leafUnit.OnAConnectionWithoutDefaults(), leafUnit, new BlockedItemReading(item, true, Entered.AddDays(2)), Mock.Of<IUpperUnitItems>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.WorkItemAge, Is.EqualTo(10), "The age counts to the asked day, whatever the item's state is today.");
                Assert.That((row.IsBlocked, row.BlockedSince), Is.EqualTo((true, (DateTime?)Entered.AddDays(2))));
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
            var feature = new Feature { Id = 7, State = "Active", StateCategory = StateCategories.Doing, StartedDate = Entered, CurrentStateEnteredAt = Entered };

            var row = RowInProgressOn(upperUnit.OnAConnectionWithoutDefaults(), upperUnit, new BlockedItemReading(feature, true, Entered.AddDays(2)), Mock.Of<IUpperUnitItems>(items => items.StatesOn(PastDay, upperUnit, It.IsAny<IReadOnlyCollection<Feature>>()) == new Dictionary<int, StateAsOf>()));

            Assert.That(row.Staleness?.Reasons, Is.EqualTo(new[] { new StaleReason(StaleReasonKind.BlockedDuration, 8, null) }));
        }

        [Test]
        public void A_leaf_units_closed_items_carry_their_named_Cycle_Times()
        {
            var leafUnit = new Team { Id = 1 };
            var leafUnitItems = Mock.Of<ILeafUnitItems>(items => items.CycleTimeData(leafUnit, Entered, PastDay, null) == new[]
            {
                new CycleTimeWorkItem(new WorkItem { Id = 5 }, new[] { AnalysisToReady }),
                new CycleTimeWorkItem(new WorkItem { Id = 6 }, Array.Empty<NamedCycleTimeValue>()),
            });

            var closed = Reader(leafUnitItems: leafUnitItems).Closed(leafUnit.OnAConnectionWithoutDefaults(), Entered, PastDay);

            ThenOnlyTheFirstHasANamedCycleTime(closed, 5, 6);
        }

        [Test]
        public void An_upper_units_closed_items_carry_their_named_Cycle_Times()
        {
            var upperUnit = new Portfolio { Id = 2 };
            var upperUnitItems = Mock.Of<IUpperUnitItems>(items => items.CycleTimeData(upperUnit, Entered, PastDay, null) == new[]
            {
                new CycleTimeFeature(new Feature { Id = 7 }, new[] { AnalysisToReady }),
                new CycleTimeFeature(new Feature { Id = 8 }, Array.Empty<NamedCycleTimeValue>()),
            });

            var closed = Reader(upperUnitItems: upperUnitItems).Closed(upperUnit.OnAConnectionWithoutDefaults(), Entered, PastDay);

            ThenOnlyTheFirstHasANamedCycleTime(closed, 7, 8);
        }

        private static void ThenOnlyTheFirstHasANamedCycleTime(IReadOnlyList<(WorkItemBase Item, FlowItem Row)> closed, int first, int second)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(closed.Select(entry => (entry.Item.Id, entry.Row.Id)), Is.EqualTo(new[] { (first, first), (second, second) }));
                Assert.That(closed[0].Row.NamedCycleTimes, Is.EqualTo(new[] { AnalysisToReady }));
                Assert.That(closed[1].Row.NamedCycleTimes, Is.Empty);
            }
        }

        private static ItemListReader Reader(IBlockedHistoryQuery? blockedHistory = null, ILeafUnitItems? leafUnitItems = null, IUpperUnitItems? upperUnitItems = null)
            => new(
                new FlowItemReader(Mock.Of<IBlockedItemService>(), new FakeLighthouseClock(new DateTimeOffset(2026, 3, 30, 9, 0, 0, TimeSpan.Zero))),
                blockedHistory ?? Mock.Of<IBlockedHistoryQuery>(),
                leafUnitItems ?? Mock.Of<ILeafUnitItems>(),
                upperUnitItems ?? Mock.Of<IUpperUnitItems>());

        private static FlowItem RowInProgressOn(UnitOnItsConnection unit, Unit asked, BlockedItemReading reading, IUpperUnitItems upperUnitItems)
        {
            var blockedHistory = new Mock<IBlockedHistoryQuery>();
            blockedHistory.Setup(history => history.InProgressAsOf(asked, PastDay)).Returns([reading]);

            return Reader(blockedHistory.Object, upperUnitItems: upperUnitItems).InProgressOn(unit, PastDay).Single().Row;
        }
    }
}
