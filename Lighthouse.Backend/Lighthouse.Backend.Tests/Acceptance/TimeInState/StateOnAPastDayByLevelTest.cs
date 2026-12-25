using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Acceptance.TimeInState.TimedUnit;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    /// <summary>
    /// The state a unit shows an item in when a past day is asked about. A change belongs to its day in the zone of
    /// the instance, on either level.
    /// </summary>
    [TestFixture(UnitLevel.Leaf)]
    [TestFixture(UnitLevel.Upper)]
    public class StateOnAPastDayByLevelTest(UnitLevel level)
    {
        private TimedUnit unit = null!;

        [SetUp]
        public void GiveTheScenarioAUnit() => unit = new TimedUnit(level, zone: TestZones.FarAheadOfUtc);

        [TearDown]
        public void RemoveTheDatabase() => unit.Dispose();

        // The instance is 14 hours ahead, so 09:00 UTC is still that day there and 11:00 UTC is already the next one.
        [TestCase(9, Review)]
        [TestCase(11, InProgress)]
        public void A_change_counts_for_the_day_of_the_instance_it_happened_on(int changeHour, string stateShown)
        {
            unit.ItemStartingIn(ToDo, "NIGHT", Day(10), new Move(InProgress, Day(10)), new Move(Review, Day(19).AddHours(changeHour)));

            Assert.That(unit.StateOn(Day(19), "NIGHT"), Is.EqualTo(stateShown));
        }
    }
}
