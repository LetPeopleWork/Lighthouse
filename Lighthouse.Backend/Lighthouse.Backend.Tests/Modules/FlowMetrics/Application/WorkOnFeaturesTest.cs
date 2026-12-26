using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class WorkOnFeaturesTest
    {
        private static readonly string[] ParentsOnTheFifth = ["F-A", "F-B", "F-C"];

        private static readonly string[] ParentsToday = ["F-A", "F-B", string.Empty, "F-D"];

        private static readonly int[] OpenBefore = [41, 44];

        private static readonly int[] OpenAfter = [41, 44, 46];

        private static readonly string[] TwoCandidates = ["41 Feature 41 2", "44 Feature 44 1"];

        private static readonly string[] CandidateOfAnotherUnit = ["45 0"];

        private UnitWorld world = null!;

        private Dictionary<int, Feature> stored = null!;

        [SetUp]
        public void GiveTheLeafUnitItsItems()
        {
            world = new UnitWorld();
            stored = [];

            InProgressFrom(1, At(3, 2), "F-A");
            InProgressFrom(2, At(3, 2), "F-B");
            InProgressFrom(3, At(3, 2), "F-A");
            world.AddWorkItem(4, At(3, 1), [("Build", At(3, 2)), ("Closed", At(3, 10))], parent: "F-C");
            InProgressFrom(5, At(3, 12), string.Empty);
            InProgressFrom(6, At(3, 12), "F-D");
            world.AddWorkItem(7, At(3, 1));

            Holds(41, "F-A", open: 2);
            Holds(42, "F-B", open: 0);
            Holds(43, "F-B", open: 0);
            Holds(44, "F-D", open: 1);
            stored[45] = world.AStoredFeature(45);
            stored[45].AddOrUpdateWorkForTeam(new Team { Id = 4, Name = "Leaf unit 4" }, 4, 4);
        }

        [TearDown]
        public void Forget() => world.Dispose();

        private IWorkOnFeatures Work => world.Get<IWorkOnFeatures>();

        [Test]
        public void The_references_of_a_day_name_each_parent_of_the_work_in_progress_then_once_and_in_order()
        {
            var past = Work.InProgressReferences(world.LeafUnit, At(3, 5));
            var today = Work.InProgressReferences(world.LeafUnit, At(3, 20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(past, Is.EqualTo(ParentsOnTheFifth));
                Assert.That(today, Is.EqualTo(ParentsToday));
            }
        }

        [Test]
        public void The_Features_of_a_day_are_the_first_stored_under_each_reference_and_a_placeholder_for_the_rest()
        {
            var past = Work.InProgress(world.LeafUnit, At(3, 5));
            var today = Work.InProgress(world.LeafUnit, At(3, 20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(past), Is.EqualTo("41 F-A, 42 F-B, -1 F-C"));
                Assert.That(Written(today), Is.EqualTo("41 F-A, 42 F-B, -1 Unknown, 44 F-D"));
            }
        }

        [Test]
        public void A_reference_stored_twice_is_warned_about_once_for_each_day()
        {
            _ = Work.InProgress(world.LeafUnit, At(3, 5)).ToList();
            _ = Work.InProgress(world.LeafUnit, At(3, 5)).ToList();
            var afterTheSameDayTwice = world.Warnings;
            _ = Work.InProgress(world.LeafUnit, At(3, 20)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(afterTheSameDayTwice, Is.EqualTo(1));
                Assert.That(world.Warnings, Is.EqualTo(2));
            }
        }

        [Test]
        public void The_references_of_a_day_are_remembered_until_the_unit_is_dropped()
        {
            var before = Work.InProgressReferences(world.LeafUnit, At(3, 20)).Count;

            InProgressFrom(8, At(3, 12), "F-E");
            var remembered = Work.InProgressReferences(world.LeafUnit, At(3, 20)).Count;
            world.Drop(world.LeafUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo(4));
                Assert.That(remembered, Is.EqualTo(4));
                Assert.That(Work.InProgressReferences(world.LeafUnit, At(3, 20)), Has.Count.EqualTo(5));
            }
        }

        [Test]
        public void Counting_the_Features_worked_on_reads_no_Feature()
        {
            var references = Work.InProgressReferences(world.LeafUnit, At(3, 20));
            var comparison = Work.Comparison(world.LeafUnit, At(3, 5), At(3, 20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That((references.Count, comparison.Count), Is.EqualTo((4, 4)));
                Assert.That(world.FeatureStore.Invocations, Is.Empty, "The references on the items are enough to count.");
            }
        }

        [Test]
        public void The_comparison_sets_the_Features_on_the_last_day_next_to_those_on_the_first()
        {
            var march = Work.Comparison(world.LeafUnit, At(3, 5), At(3, 20));
            var earlier = Work.Comparison(world.LeafUnit, At(3, 1), At(3, 5));

            using (Assert.EnterMultipleScope())
            {
                Assert.That((march.Count, march.Comparison.Direction, march.Comparison.PreviousValue), Is.EqualTo((4, "up", "3")));
                Assert.That((earlier.Count, earlier.Comparison.Direction, earlier.Comparison.PreviousValue), Is.EqualTo((3, "up", "0")));
            }
        }

        [Test]
        public void Features_with_open_work_are_those_the_unit_itself_still_has_work_left_on()
        {
            var before = Work.WithOpenWork(world.LeafUnit);
            Holds(46, "F-F", open: 3);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before.Select(feature => feature.Id), Is.EqualTo(OpenBefore));
                Assert.That(Work.WithOpenWork(world.LeafUnit).Select(feature => feature.Id), Is.EqualTo(OpenAfter));
            }
        }

        [Test]
        public void Forecast_input_candidates_count_the_work_of_the_unit_and_its_open_work_on_each_Feature_handed_in()
        {
            var two = Work.ForecastInputCandidates(world.LeafUnit, [stored[41], stored[44]]);
            var ofAnotherUnit = Work.ForecastInputCandidates(world.LeafUnit, [stored[45]]);
            var withoutWork = Work.ForecastInputCandidates(new Team { Id = 9, Name = "Leaf unit 9" }, []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((two.CurrentWipCount, two.BacklogCount), Is.EqualTo((5, 6)));
                Assert.That((withoutWork.CurrentWipCount, withoutWork.BacklogCount), Is.EqualTo((0, 0)));
                Assert.That(two.Features.Select(candidate => $"{candidate.Id} {candidate.Name} {candidate.RemainingWork}"), Is.EqualTo(TwoCandidates));
                Assert.That(ofAnotherUnit.Features.Select(candidate => $"{candidate.Id} {candidate.RemainingWork}"), Is.EqualTo(CandidateOfAnotherUnit));
            }
        }

        private static DateTime At(int month, int day) => UnitWorld.At(month, day);

        private static string Written(IEnumerable<Feature> features)
            => string.Join(", ", features.Select(feature => $"{feature.Id} {feature.ReferenceId}"));

        private void InProgressFrom(int id, DateTime started, string parent)
            => world.AddWorkItem(id, At(3, 1), [("Build", started)], parent: parent);

        private void Holds(int id, string reference, int open)
        {
            var feature = world.AStoredFeature(id, reference: reference);
            feature.AddOrUpdateWorkForTeam(world.LeafUnit, open, 5);
            stored[id] = feature;
        }
    }
}
