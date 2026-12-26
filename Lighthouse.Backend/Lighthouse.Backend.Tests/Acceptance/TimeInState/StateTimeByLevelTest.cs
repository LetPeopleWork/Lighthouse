using Lighthouse.Backend.Models;
using static Lighthouse.Backend.Tests.Acceptance.TimeInState.TimedUnit;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    /// <summary>
    /// The time per state and the flow efficiency a unit answers with, asked at the port its metrics are read through: which stored
    /// items it reads, and which of the unit's settings it hands on. A unit on either level answers alike.
    /// </summary>
    [TestFixture(UnitLevel.Leaf)]
    [TestFixture(UnitLevel.Upper)]
    public class StateTimeByLevelTest(UnitLevel level)
    {
        private const double Tolerance = 0.001;

        private static readonly string[] DoingStates = [InProgress, Review, Test];
        private static readonly double[] ReviewDaysDescending = [30, 20, 10];
        private static readonly string[] InsideAndRunning = ["INSIDE", "RUNNING"];
        private static readonly string[] OnlyInside = ["INSIDE"];
        private static readonly string[] OnlyHealthy = ["HEALTHY"];
        private static readonly double[] CompletedDays = [19, 15, 0];
        private static readonly double[] RunningDays = [4, 0, 0];
        private static readonly double[] TotalDays = [23, 15, 0];
        private static readonly double[] MeanDays = [4.75, 5, 0];
        private static readonly double?[] MedianDays = [4, 3, null];
        private static readonly int[] ItemsPerState = [4, 2, 0];
        private static readonly int[] FortyOneFourTimes = [41, 41, 41, 41];

        private TimedUnit unit = null!;

        [TearDown]
        public void RemoveTheDatabase() => unit.Dispose();

        [Test]
        public void There_is_a_bar_per_Doing_state_in_workflow_order_with_its_finished_and_running_days()
        {
            GivenItemsThatWentToAndFro();

            var bars = unit.Bars().States;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(bars.Select(bar => bar.State), Is.EqualTo(DoingStates));
                Assert.That(bars.Select(bar => bar.CompletedContributionDays), Is.EqualTo(CompletedDays).Within(Tolerance));
                Assert.That(bars.Select(bar => bar.OngoingContributionDays), Is.EqualTo(RunningDays).Within(Tolerance));
                Assert.That(bars.Select(bar => bar.TotalDays), Is.EqualTo(TotalDays).Within(Tolerance));
                Assert.That(bars.Select(bar => bar.MeanDays), Is.EqualTo(MeanDays).Within(Tolerance));
                Assert.That(bars.Select(bar => bar.MedianDays), Is.EqualTo(MedianDays));
                Assert.That(bars.Select(bar => bar.ItemCount), Is.EqualTo(ItemsPerState));
            }
        }

        [Test]
        public void The_drill_down_of_a_state_adds_up_each_item_that_was_there()
        {
            GivenItemsThatWentToAndFro();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DaysPerItem(InProgress), Is.EquivalentTo(new Dictionary<string, double> { ["A"] = 9, ["B"] = 8, ["C"] = 6 }));
                Assert.That(DaysPerItem(Review), Is.EquivalentTo(new Dictionary<string, double> { ["A"] = 11, ["B"] = 4 }));
                Assert.That(DaysPerItem(Test), Is.Empty);
            }
        }

        [Test]
        public void With_wait_states_but_no_Doing_time_in_the_dates_the_efficiency_has_no_data()
        {
            unit = new TimedUnit(level, settings => settings.WaitStates = [Review]);
            unit.Item("BEFORE", Day(-60), new Move(Review, Day(-50)), new Move(Done, Day(-40)));

            var efficiency = unit.FlowEfficiency();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(efficiency.IsConfigured, Is.True);
                Assert.That(efficiency.HasDataInScope, Is.False);
            }
        }

        [Test]
        public void The_drill_down_lists_the_items_longest_first_with_what_the_dialog_shows()
        {
            GivenThreeItemsReviewedForTenTwentyAndThirtyDays();

            var items = unit.ItemsIn(Review).Items;

            Assert.That(items.Select(item => item.DaysContributed), Is.EqualTo(ReviewDaysDescending).Within(Tolerance));
            var longest = items[0];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(longest.WorkItemId, Is.EqualTo(unit.IdOf("THIRTY")));
                Assert.That(longest.Title, Is.EqualTo("Item THIRTY"));
                Assert.That(longest.Type, Is.EqualTo("Story"));
                Assert.That(longest.State, Is.EqualTo(Done));
                Assert.That(longest.StateCategory, Is.EqualTo(nameof(StateCategories.Done)));
                Assert.That(longest.Url, Is.EqualTo("https://example.test/THIRTY"));
            }
        }

        [Test]
        public void The_bars_add_up_only_the_selected_items()
        {
            GivenThreeItemsReviewedForTenTwentyAndThirtyDays();

            var all = unit.Bars().States[1].TotalDays;
            var selected = unit.Bars([unit.IdOf("TEN"), unit.IdOf("TWENTY")]).States[1].TotalDays;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(all, Is.EqualTo(60).Within(Tolerance));
                Assert.That(selected, Is.EqualTo(30).Within(Tolerance));
            }
        }

        [Test]
        public void Items_outside_the_dates_or_back_in_To_Do_are_not_counted()
        {
            unit = new TimedUnit(level);
            unit.Item("INSIDE", Day(10), new Move(Review, Day(10)), new Move(Done, Day(20)));
            unit.Item("BEFORE", Day(-60), new Move(Done, Day(-40)));
            unit.Item("BACK", Day(10), new Move(Review, Day(15)), new Move(ToDo, Day(25)));
            unit.Item("RUNNING", Day(30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.Candidates(), Is.EquivalentTo(InsideAndRunning));
                Assert.That(unit.ItemsIn(Review).Items.Select(item => item.ReferenceId), Is.EqualTo(OnlyInside));
                Assert.That(unit.Bars().States[1].TotalDays, Is.EqualTo(10).Within(Tolerance));
            }
        }

        [Test]
        public void Without_any_item_there_are_no_bars()
        {
            unit = new TimedUnit(level);

            Assert.That(unit.Bars().States, Is.Empty);
        }

        [Test]
        public void Items_with_missing_dates_are_left_out_instead_of_failing_the_answer()
        {
            unit = new TimedUnit(level);
            unit.Item("HEALTHY", Day(10), new Move(Done, Day(20)));
            unit.ItemWithStoredDates("NEVER-STARTED", Day(10), item => item.StartedDate = null, new Move(Done, Day(15)));
            unit.ItemWithStoredDates("NO-ENTRY", Day(10), item =>
            {
                item.StartedDate = null;
                item.CurrentStateEnteredAt = null;
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.Candidates(), Is.EqualTo(OnlyHealthy));
                Assert.That(unit.Bars().States[0].TotalDays, Is.EqualTo(10).Within(Tolerance));
            }
        }

        [TestCase(Review, 50)]
        [TestCase("Verification", 25)]
        public void Flow_efficiency_counts_the_unit_wait_states_be_they_a_state_or_a_mapping(string waitState, double expectedPercent)
        {
            unit = new TimedUnit(level, settings =>
            {
                settings.StateMappings = waitState == Review ? [] : [new StateMapping { Name = waitState, States = [Review, Test] }];
                settings.WaitStates = [waitState];
            });
            // A sync stores the name of a mapping, never the states it groups.
            var afterReview = waitState == Review ? Test : waitState;
            unit.Item("A", Day(10), new Move(waitState, Day(15)), new Move(afterReview, Day(25)), new Move(Done, Day(30)));

            var efficiency = unit.FlowEfficiency();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(efficiency.IsConfigured, Is.True);
                Assert.That(efficiency.EfficiencyPercent, Is.EqualTo(expectedPercent).Within(Tolerance));
                Assert.That(efficiency.TotalDoingDays, Is.EqualTo(20).Within(Tolerance));
            }
        }

        [Test]
        public void Flow_efficiency_without_wait_states_is_not_configured()
        {
            unit = new TimedUnit(level);
            unit.Item("A", Day(10), new Move(Done, Day(20)));

            var efficiency = unit.FlowEfficiency();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(efficiency.IsConfigured, Is.False);
                Assert.That(efficiency.HasDataInScope, Is.True);
                Assert.That(efficiency.EfficiencyPercent, Is.Zero);
            }
        }

        [Test]
        public void Wait_states_leave_every_other_metric_as_it_is()
        {
            unit = new TimedUnit(level, settings => settings.WaitStates = [Review]);
            GivenItemsReviewed();

            var throughput = unit.Throughput();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.Bars().States[1].TotalDays, Is.EqualTo(60).Within(Tolerance));
                Assert.That(throughput.Total, Is.EqualTo(3));
                Assert.That(throughput.GetCountOnDay(45), Is.EqualTo(3));
                Assert.That(unit.CycleTimePercentiles(), Is.EqualTo(FortyOneFourTimes));
            }
        }

        // Three items, one of them going back and forth and one still running; none ever reached Test.
        private void GivenItemsThatWentToAndFro()
        {
            unit = new TimedUnit(level);
            unit.Item("A", Day(10), new Move(Review, Day(12)), new Move(InProgress, Day(15)), new Move(Review, Day(22)), new Move(Done, Day(30)));
            unit.Item("B", Day(170), new Move(Review, Day(174)), new Move(InProgress, Day(178)));
            unit.Item("C", Day(40), new Move(Done, Day(46)));
        }

        private Dictionary<string, double> DaysPerItem(string state)
            => unit.ItemsIn(state).Items.ToDictionary(item => item.ReferenceId, item => item.DaysContributed);

        private void GivenThreeItemsReviewedForTenTwentyAndThirtyDays()
        {
            unit = new TimedUnit(level);
            GivenItemsReviewed();
        }

        private void GivenItemsReviewed()
        {
            foreach (var (reference, days) in new[] { ("TEN", 10), ("TWENTY", 20), ("THIRTY", 30) })
            {
                unit.Item(reference, Day(5), new Move(Review, Day(10)), new Move(Test, Day(10 + days)), new Move(Done, Day(45)));
            }
        }
    }

    [TestFixture]
    public class SharedItemStateTimeTest
    {
        private static readonly string[] OnlyShared = ["SHARED"];

        [Test]
        public void An_item_that_a_second_upper_unit_claims_too_still_counts_for_the_first()
        {
            using var unit = new TimedUnit(UnitLevel.Upper);
            unit.ItemAlsoHeldBy(unit.AddUnit(), "SHARED", Day(10), new Move(Done, Day(20)));

            Assert.That(unit.Candidates(), Is.EqualTo(OnlyShared));
        }
    }
}
