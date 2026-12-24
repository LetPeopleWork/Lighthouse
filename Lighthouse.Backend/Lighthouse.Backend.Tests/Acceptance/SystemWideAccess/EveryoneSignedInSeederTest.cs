namespace Lighthouse.Backend.Tests.Acceptance.SystemWideAccess
{
    /// <summary>
    /// Whatever a database holds when the instance starts, two starts leave exactly one everyone-signed-in setting:
    /// stored as off when there was none, and never changed when there was one.
    /// </summary>
    [TestFixture]
    public class EveryoneSignedInSeederTest
    {
        private EveryoneSignedInScenario scenario = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => scenario = new EveryoneSignedInScenario();

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [TestCase(StoredBefore.Nothing, false, TestName = "A_start_with_no_stored_everyone_signed_in_setting_stores_it_as_off_and_a_later_start_keeps_it")]
        [TestCase(StoredBefore.On, true, TestName = "A_later_start_never_changes_an_everyone_signed_in_setting_stored_as_on")]
        [TestCase(StoredBefore.Off, false, TestName = "A_later_start_never_changes_an_everyone_signed_in_setting_stored_as_off")]
        public async Task Two_starts_leave_one_setting_and_never_change_a_stored_one(StoredBefore storedBefore, bool onAfterwards)
        {
            TheDatabaseHolds(storedBefore);
            await scenario.TheInstanceHasStarted();
            var afterTheFirstStart = scenario.TheStoredRows();

            await scenario.TheInstanceHasStarted();

            var afterTheSecondStart = scenario.TheStoredRows();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(afterTheSecondStart.Select(row => row.On), Is.EqualTo(new[] { onAfterwards }), $"WHAT: with {storedBefore} stored before, two starts left the switches {string.Join(", ", afterTheSecondStart)}. WHY: the switch is one row, off unless a System Admin turned it on, and a start must never open the instance to everyone. HOW: let the seeder insert the switch off only when no row exists, and leave an existing row alone.");
                Assert.That(afterTheSecondStart, Is.EqualTo(afterTheFirstStart), "WHAT: the second start changed the stored switch. WHY: a start that rewrites the row would change its token and make a System Admin's open page fail with a conflict. HOW: write nothing when the row exists.");
            }
        }

        private void TheDatabaseHolds(StoredBefore storedBefore)
        {
            if (storedBefore != StoredBefore.Nothing)
            {
                scenario.TheSwitchIsStored(on: storedBefore == StoredBefore.On);
            }
        }

        public enum StoredBefore
        {
            Nothing,
            On,
            Off,
        }
    }
}
