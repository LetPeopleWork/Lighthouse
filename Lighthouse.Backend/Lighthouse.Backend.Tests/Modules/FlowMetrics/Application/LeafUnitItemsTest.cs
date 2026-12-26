using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class LeafUnitItemsTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheLeafUnitItsItems()
        {
            world = new UnitWorld();

            world.AddWorkItem(1, At(3, 1), [("Analysis", At(3, 2)), ("Build", At(3, 8))]);
            world.AddWorkItem(2, At(3, 1), [("Analysis", At(3, 3)), ("Build", At(3, 4, 1)), ("Closed", At(3, 10))]);
            world.AddWorkItem(3, At(3, 1), [("Analysis", At(3, 12))]);
            world.AddWorkItem(4, At(3, 1), [("Analysis", At(3, 5)), ("Build", At(3, 10, 9)), ("Closed", At(3, 10, 23, 30))]);
            world.AddWorkItem(5, At(2, 1), [("Analysis", At(2, 20)), ("Build", At(2, 23)), ("Closed", At(2, 25))]);
        }

        [TearDown]
        public void Forget() => world.Dispose();

        private ILeafUnitItems Items => world.Get<ILeafUnitItems>();

        [Test]
        public void The_items_in_progress_on_a_day_are_in_the_state_of_that_day()
        {
            var early = Items.InProgressOn(world.LeafUnit, At(3, 5));
            var later = Items.InProgressOn(world.LeafUnit, At(3, 12));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(early), Is.EqualTo("1 Analysis Doing, 2 Build Doing, 4 Analysis Doing"));
                Assert.That(Written(later), Is.EqualTo("1 Build Doing, 3 Analysis Doing"));
            }
        }

        [Test]
        public void The_items_in_progress_on_a_day_are_remembered_until_the_unit_is_dropped()
        {
            var before = Written(Items.InProgressOn(world.LeafUnit, At(3, 12)));

            world.AddWorkItem(6, At(3, 1), [("Build", At(3, 11))]);
            var remembered = Written(Items.InProgressOn(world.LeafUnit, At(3, 12)));
            world.Drop(world.LeafUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo("1 Build Doing, 3 Analysis Doing"));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Written(Items.InProgressOn(world.LeafUnit, At(3, 12))), Is.EqualTo("1 Build Doing, 3 Analysis Doing, 6 Build Doing"));
            }
        }

        [Test]
        public void Cycle_Time_data_lists_the_items_closed_in_the_period_with_every_named_Cycle_Time()
        {
            var march = Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15));
            var february = Items.CycleTimeData(world.LeafUnit, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(march), Is.EqualTo("2 [7=7 8=8], 4 [7=2 8=7]"));
                Assert.That(Written(february), Is.EqualTo("5 [7=3 8=6]"));
            }
        }

        [Test]
        public void Cycle_Time_data_of_a_definition_lists_its_items_with_that_Cycle_Time_only()
        {
            var all = Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15));
            var fromBuild = Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15), 7);
            var fromAnalysis = Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15), 8);
            var fromAnalysisInFebruary = Items.CycleTimeData(world.LeafUnit, At(2, 14), At(2, 28), 8);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(all, Has.Count.EqualTo(2));
                Assert.That(Written(fromBuild), Is.EqualTo("2 [7=7], 4 [7=2]"));
                Assert.That(Written(fromAnalysis), Is.EqualTo("2 [8=8], 4 [8=7]"));
                Assert.That(Written(fromAnalysisInFebruary), Is.EqualTo("5 [8=6]"));
                Assert.That(Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15), 99), Is.Empty);
            }
        }

        [Test]
        public void Cycle_Time_data_is_remembered_until_the_unit_is_dropped()
        {
            string Plain() => Written(Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15)));
            string Named() => Written(Items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15), 7));
            var before = (Plain(), Named());

            world.AddWorkItem(6, At(3, 1), [("Build", At(3, 12)), ("Closed", At(3, 14))]);
            var remembered = (Plain(), Named());
            world.Drop(world.LeafUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo(("2 [7=7 8=8], 4 [7=2 8=7]", "2 [7=7], 4 [7=2]")));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Plain(), Is.EqualTo("2 [7=7 8=8], 4 [7=2 8=7], 6 [7=3 8=3]"));
                Assert.That(Named(), Is.EqualTo("2 [7=7], 4 [7=2], 6 [7=3]"));
            }
        }

        [Test]
        public void An_item_in_progress_on_a_day_says_when_it_entered_the_state_it_was_in_then()
        {
            var early = Items.InProgressOn(world.LeafUnit, At(3, 5));

            Assert.That(EnteredAt(early), Is.EqualTo("1 03-02 09:00, 2 03-04 01:00, 4 03-05 09:00"));
        }

        [Test]
        public void An_item_without_a_state_change_up_to_the_day_keeps_its_state_and_the_moment_it_entered_it()
        {
            var withoutHistory = world.AddWorkItem(7, At(3, 1));
            var movedAfterTheDay = world.AddWorkItem(8, At(3, 1), [("Build", At(3, 7))]);
            foreach (var item in new[] { withoutHistory, movedAfterTheDay })
            {
                item.State = "Build";
                item.StateCategory = StateCategories.Doing;
                item.StartedDate = At(3, 2);
                item.CurrentStateEnteredAt = At(3, 7);
            }

            var early = Items.InProgressOn(world.LeafUnit, At(3, 5)).Where(item => item.Id > 6).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(early), Is.EqualTo("7 Build Doing, 8 Build Doing"));
                Assert.That(EnteredAt(early), Is.EqualTo("7 03-07 09:00, 8 03-07 09:00"));
            }
        }

        private static string EnteredAt(IEnumerable<WorkItem> items)
            => string.Join(", ", items.OrderBy(item => item.Id).Select(item => string.Create(CultureInfo.InvariantCulture, $"{item.Id} {item.CurrentStateEnteredAt:MM-dd HH:mm}")));

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => UnitWorld.At(month, day, hour, minute);

        private static string Written(IEnumerable<WorkItem> items)
            => string.Join(", ", items.OrderBy(item => item.Id).Select(item => $"{item.Id} {item.State} {item.StateCategory}"));

        private static string Written(IEnumerable<CycleTimeWorkItem> items)
            => string.Join(", ", items.OrderBy(item => item.WorkItem.Id).Select(item => $"{item.WorkItem.Id} [{string.Join(' ', item.NamedCycleTimes.OrderBy(value => value.DefinitionId).Select(value => $"{value.DefinitionId}={value.Days}"))}]"));
    }
}
