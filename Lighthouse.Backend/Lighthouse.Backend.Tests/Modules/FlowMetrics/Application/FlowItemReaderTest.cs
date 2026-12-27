using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    public class FlowItemReaderTest
    {
        private readonly FlowItemReader reader = new(Mock.Of<IBlockedItemService>(), new FakeLighthouseClock(new DateTimeOffset(2026, 3, 30, 9, 0, 0, TimeSpan.Zero)));

        [TestCase(StateCategories.Doing, 11)]
        [TestCase(StateCategories.Done, 0)]
        public void Only_an_item_still_open_is_aged_as_of_the_day_asked_about(StateCategories category, int expectedAge)
        {
            var workItem = new WorkItem { Id = 5, Name = "Item", StateCategory = category, StartedDate = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc) };

            var row = reader.RowsOnDay(new Team { Id = 1 }.OnAConnectionWithoutDefaults(), [workItem], new DateOnly(2026, 3, 11)).Single();

            Assert.That(row.WorkItemAge, Is.EqualTo(expectedAge));
        }

        [Test]
        public void Only_a_Feature_has_a_size_and_an_owning_unit()
        {
            var leafUnit = new Team { Id = 1, Name = "Payments" };
            var feature = new Feature(leafUnit, 2) { Id = 7, OwningTeam = "Payments" };

            var rows = reader.Rows(new Portfolio { Id = 3 }.OnAConnectionWithoutDefaults(), [feature, new WorkItem { Id = 8 }]);

            Assert.That(
                rows.Select(row => (row.IsFeature, row.Size, row.OwningUnitName)),
                Is.EqualTo(new (bool, int?, string?)[] { (true, 2, "Payments"), (false, null, null) }));
        }

        [Test]
        public void An_item_of_another_kind_than_the_unit_holds_is_never_called_blocked()
        {
            var everythingIsBlocked = new Mock<IBlockedItemService>();
            everythingIsBlocked.Setup(service => service.IsBlocked(It.IsAny<Feature>(), It.IsAny<Portfolio>())).Returns(true);
            var readerOfBlockedItems = new FlowItemReader(everythingIsBlocked.Object, new FakeLighthouseClock(new DateTimeOffset(2026, 3, 30, 9, 0, 0, TimeSpan.Zero)));

            var rows = readerOfBlockedItems.Rows(new Portfolio { Id = 3 }.OnAConnectionWithoutDefaults(), [new Feature { Id = 7 }, new WorkItem { Id = 8 }]);

            Assert.That(rows.Select(row => (row.Id, row.IsBlocked)), Is.EqualTo(new[] { (7, true), (8, false) }));
        }
    }
}
