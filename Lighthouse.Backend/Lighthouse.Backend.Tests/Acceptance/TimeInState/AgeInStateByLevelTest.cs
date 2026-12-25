using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Acceptance.TimeInState.TimedUnit;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    /// <summary>
    /// The age-in-state percentiles a unit answers with: worked out from the items it closed in the dates, with the
    /// last Doing state repeating its Cycle Time. A unit on either level answers alike.
    /// </summary>
    [TestFixture(UnitLevel.Leaf)]
    [TestFixture(UnitLevel.Upper)]
    public class AgeInStateByLevelTest(UnitLevel level)
    {
        private static readonly string[] DoingStates = [InProgress, Review, Test];
        private static readonly int[] AgesLeavingInProgress = [3, 6, 6, 6];
        private static readonly int[] AgesLeavingReview = [9, 9, 9, 9];
        private static readonly int[] CycleTimes = [10, 20, 20, 20];

        private TimedUnit unit = null!;

        [SetUp]
        public void GiveTheScenarioAUnit() => unit = new TimedUnit(level);

        [TearDown]
        public void RemoveTheDatabase() => unit.Dispose();

        [Test]
        public void Each_Doing_state_shows_the_age_at_which_the_items_closed_in_the_dates_left_it()
        {
            unit.Item("FROM-IN-PROGRESS", Day(10), new Move(Done, Day(19)));
            unit.Item("FROM-REVIEW", Day(10), new Move(Review, Day(12)), new Move(Done, Day(29)));
            unit.Item("FROM-TEST", Day(10), new Move(Review, Day(15)), new Move(Test, Day(18)), new Move(Done, Day(39)));
            unit.Item("BEFORE", Day(-90), new Move(Review, Day(-70)), new Move(Test, Day(-50)), new Move(Done, Day(-30)));
            unit.Item("RUNNING", Day(10), new Move(Review, Day(40)));

            var answer = unit.AgeInState();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Select(entry => entry.State), Is.EqualTo(DoingStates));
                Assert.That(answer[0].Percentiles.Select(percentile => percentile.Value), Is.EqualTo(AgesLeavingInProgress));
                Assert.That(answer[1].Percentiles.Select(percentile => percentile.Value), Is.EqualTo(AgesLeavingReview));
                Assert.That(answer[2].Percentiles.Select(percentile => percentile.Value), Is.EqualTo(CycleTimes));
                Assert.That(unit.CycleTimePercentiles(), Is.EqualTo(CycleTimes));
            }
        }

        // The instance is 14 hours ahead, so 09:00 UTC is still that day there and 11:00 UTC is already the next one.
        [TestCase(9, 11, 11)]
        [TestCase(11, 9, 9)]
        public void The_age_at_leaving_a_state_counts_the_days_of_the_instance(int startHour, int exitHour, int days)
        {
            unit.Dispose();
            unit = new TimedUnit(level, zone: TestZones.FarAheadOfUtc);
            unit.Item("NIGHT", Day(10).AddHours(startHour), new Move(Done, Day(19).AddHours(exitHour)));

            var leavingInProgress = unit.AgeInState()[0];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(leavingInProgress.State, Is.EqualTo(InProgress));
                Assert.That(leavingInProgress.Percentiles.Select(percentile => percentile.Value), Is.EqualTo(Enumerable.Repeat(days, 4)));
            }
        }

        [Test]
        public void With_nothing_closed_in_the_dates_there_is_nothing_to_show()
        {
            unit.Item("RUNNING", Day(10), new Move(Review, Day(40)));

            Assert.That(unit.AgeInState(), Is.Empty);
        }
    }
}
