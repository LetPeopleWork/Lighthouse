using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class LeafUnitCreatedItemsTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheLeafUnitItsItems()
        {
            world = new UnitWorld();

            world.AddWorkItem(1, At(3, 1), type: "Story");
            world.AddWorkItem(2, At(3, 2), type: "BUG");
            world.AddWorkItem(3, At(3, 10, 23, 30), type: "story");
            world.AddWorkItem(4, At(3, 12), type: "Task");
            world.AddWorkItem(5, At(2, 27), type: "Story");
        }

        [TearDown]
        public void Forget() => world.Dispose();

        [Test]
        public void Items_of_the_named_types_are_counted_on_the_day_of_the_instance_they_were_created()
        {
            var storiesAndBugs = Created(["sTory", "Bug"], At(3, 1), At(3, 12));
            var tasks = Created(["Task"], At(3, 1), At(3, 12));
            var shorter = Created(["sTory", "Bug"], At(3, 1), At(3, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(storiesAndBugs), Is.EqualTo("1 1 0 0 0 0 0 0 0 0 1 0"));
                Assert.That(Written(tasks), Is.EqualTo("0 0 0 0 0 0 0 0 0 0 0 1"));
                Assert.That(Written(shorter), Is.EqualTo("1 1 0 0 0 0 0 0 0 0"));
            }
        }

        [Test]
        public void Dates_in_which_nothing_was_created_still_have_every_day()
        {
            var stories = Created(["Story"], At(3, 2), At(3, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stories.Total, Is.Zero);
                Assert.That(Written(stories), Is.EqualTo("0 0 0 0 0 0 0 0 0"), "One item was created the day before and one the day after.");
            }
        }

        [Test]
        public void The_created_items_are_remembered_until_the_unit_is_dropped()
        {
            var before = Written(Created(["Story"], At(3, 1), At(3, 4)));

            world.AddWorkItem(6, At(3, 3), type: "Story");
            var remembered = Written(Created(["Story"], At(3, 1), At(3, 4)));
            world.Drop(world.LeafUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo("1 0 0 0"));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Written(Created(["Story"], At(3, 1), At(3, 4))), Is.EqualTo("1 0 1 0"));
            }
        }

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => UnitWorld.At(month, day, hour, minute);

        private static string Written(RunChartData chart) => string.Join(' ', chart.CountPerDay);

        private RunChartData Created(string[] types, DateTime first, DateTime last)
            => world.Get<ILeafUnitCreatedItems>().Of(world.LeafUnit, types, first, last);
    }
}
