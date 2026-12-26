using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class UpperUnitItemsTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheUpperUnitItsItems()
        {
            world = new UnitWorld();

            world.AddUpperFeatureThatWent(1, At(3, 1), ("Analysis", At(3, 2)), ("Build", At(3, 8)));
            world.AddUpperFeatureThatWent(2, At(3, 1), ("Analysis", At(3, 3)), ("Build", At(3, 4, 1)), ("Closed", At(3, 10)));
            world.AddUpperFeatureThatWent(3, At(3, 1), ("Analysis", At(3, 12)));
            world.AddUpperFeatureThatWent(4, At(3, 1), ("Analysis", At(3, 5)), ("Build", At(3, 10, 9)), ("Closed", At(3, 10, 23, 30)));
            world.AddUpperFeatureThatWent(5, At(2, 1), ("Analysis", At(2, 20)), ("Build", At(2, 23)), ("Closed", At(2, 25)));
        }

        [TearDown]
        public void Forget() => world.Dispose();

        private IUpperUnitItems Items => world.Get<IUpperUnitItems>();

        [Test]
        public void The_items_in_progress_on_a_day_are_handed_out_as_stored_with_their_state_of_that_day_beside_them()
        {
            var early = Items.InProgressOn(world.UpperUnit, At(3, 5)).ToList();
            var later = Items.InProgressOn(world.UpperUnit, At(3, 12)).ToList();
            var statesThen = Items.StatesOn(At(3, 5), world.UpperUnit, early);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(early), Is.EqualTo("1 Build, 2 Closed, 4 Closed"));
                Assert.That(Written(later), Is.EqualTo("1 Build, 3 Analysis"));
                Assert.That(string.Join(", ", statesThen.OrderBy(state => state.Key).Select(state => $"{state.Key} {state.Value.State}")), Is.EqualTo("1 Analysis, 2 Build, 4 Analysis"));
            }
        }

        [Test]
        public void The_items_in_progress_on_a_day_are_remembered_until_the_unit_is_dropped()
        {
            var before = Written(Items.InProgressOn(world.UpperUnit, At(3, 12)));

            world.AddUpperFeatureThatWent(6, At(3, 1), ("Build", At(3, 11)));
            var remembered = Written(Items.InProgressOn(world.UpperUnit, At(3, 12)));
            world.Drop(world.UpperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo("1 Build, 3 Analysis"));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Written(Items.InProgressOn(world.UpperUnit, At(3, 12))), Is.EqualTo("1 Build, 3 Analysis, 6 Build"));
            }
        }

        [Test]
        public void Cycle_Time_data_lists_the_items_closed_in_the_period_with_every_named_Cycle_Time()
        {
            var march = Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15));
            var february = Items.CycleTimeData(world.UpperUnit, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(march), Is.EqualTo("2 [7=7 8=8], 4 [7=2 8=7]"));
                Assert.That(Written(february), Is.EqualTo("5 [7=3 8=6]"));
            }
        }

        [Test]
        public void Cycle_Time_data_of_a_definition_lists_its_items_with_that_Cycle_Time_only()
        {
            var all = Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15));
            var fromBuild = Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15), 7);
            var fromAnalysis = Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15), 8);
            var fromAnalysisInFebruary = Items.CycleTimeData(world.UpperUnit, At(2, 14), At(2, 28), 8);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(all, Has.Count.EqualTo(2));
                Assert.That(Written(fromBuild), Is.EqualTo("2 [7=7], 4 [7=2]"));
                Assert.That(Written(fromAnalysis), Is.EqualTo("2 [8=8], 4 [8=7]"));
                Assert.That(Written(fromAnalysisInFebruary), Is.EqualTo("5 [8=6]"));
                Assert.That(Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15), 99), Is.Empty);
            }
        }

        [Test]
        public void Cycle_Time_data_is_remembered_until_the_unit_is_dropped()
        {
            string Plain() => Written(Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15)));
            string Named() => Written(Items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15), 7));
            var before = (Plain(), Named());

            world.AddUpperFeatureThatWent(6, At(3, 1), ("Build", At(3, 12)), ("Closed", At(3, 14)));
            var remembered = (Plain(), Named());
            world.Drop(world.UpperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo(("2 [7=7 8=8], 4 [7=2 8=7]", "2 [7=7], 4 [7=2]")));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Plain(), Is.EqualTo("2 [7=7 8=8], 4 [7=2 8=7], 6 [7=3 8=3]"));
                Assert.That(Named(), Is.EqualTo("2 [7=7], 4 [7=2], 6 [7=3]"));
            }
        }

        [TestCase(UnitLevel.Leaf)]
        [TestCase(UnitLevel.Upper)]
        public void The_items_still_to_be_finished_are_those_to_do_or_in_progress(UnitLevel level)
        {
            world.AddWorkItem(11, At(3, 1));
            world.AddWorkItem(12, At(3, 1), [("Build", At(3, 2))]);
            world.AddWorkItem(13, At(3, 1), [("Build", At(3, 2)), ("Closed", At(3, 3))]);
            world.AddUpperFeatureThatWent(6, At(3, 1));

            var open = level == UnitLevel.Leaf
                ? world.Get<ILeafUnitItems>().ToDoOrInProgress(world.LeafUnit).Select(item => item.Id)
                : Items.ToDoOrInProgress(world.UpperUnit).Select(item => item.Id);

            Assert.That(string.Join(", ", open.Order()), Is.EqualTo(level == UnitLevel.Leaf ? "11, 12" : "1, 3, 6"));
        }

        [Test]
        public void The_state_of_a_day_is_the_last_one_entered_by_then_and_an_item_without_one_is_left_out()
        {
            Feature[] items = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, world.AddUpperFeatureThatWent(6, At(3, 1))];

            var states = Items.StatesOn(At(3, 11), world.UpperUnit, items);

            Assert.That(string.Join(", ", states.OrderBy(state => state.Key).Select(state => string.Create(CultureInfo.InvariantCulture, $"{state.Key} {state.Value.State} {state.Value.StateCategory} {state.Value.EnteredAt:MM-dd HH:mm}"))),
                Is.EqualTo("1 Build Doing 03-08 09:00, 2 Closed Done 03-10 09:00"), "3 moved after the day and 6 never moved.");
        }

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => UnitWorld.At(month, day, hour, minute);

        private static string Written(IEnumerable<Feature> items)
            => string.Join(", ", items.OrderBy(item => item.Id).Select(item => $"{item.Id} {item.State}"));

        private static string Written(IEnumerable<CycleTimeFeature> items)
            => string.Join(", ", items.OrderBy(item => item.Feature.Id).Select(item => $"{item.Feature.Id} [{string.Join(' ', item.NamedCycleTimes.OrderBy(value => value.DefinitionId).Select(value => $"{value.DefinitionId}={value.Days}"))}]"));
    }
}
