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
        private static readonly int[] AgesPerState = [3, 6, 10];

        private TimedUnit unit = null!;

        [SetUp]
        public void GiveTheScenarioAUnit() => unit = new TimedUnit(level);

        [TearDown]
        public void RemoveTheDatabase() => unit.Dispose();

        [Test]
        public void Each_Doing_state_shows_the_age_at_which_the_items_closed_in_the_dates_left_it()
        {
            unit.Item("CLOSED", Day(10), new Move(Review, Day(12)), new Move(Test, Day(15)), new Move(Done, Day(19)));
            unit.Item("BEFORE", Day(-90), new Move(Review, Day(-70)), new Move(Test, Day(-50)), new Move(Done, Day(-30)));
            unit.Item("RUNNING", Day(10), new Move(Review, Day(40)));

            var answer = unit.AgeInState();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Select(entry => entry.State), Is.EqualTo(DoingStates));
                Assert.That(answer.Select(entry => entry.Percentiles[0].Value), Is.EqualTo(AgesPerState));
                Assert.That(answer[0].Percentiles.Select(percentile => percentile.Value), Is.All.EqualTo(3));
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
