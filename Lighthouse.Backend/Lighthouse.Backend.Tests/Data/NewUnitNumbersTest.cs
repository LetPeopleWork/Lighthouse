using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A number names one unit on any level, also when two units are created at the same moment. The same scenario runs on
    /// Postgres in <c>NewUnitNumbersOnPostgresTests</c>, where two writers wait for each other differently.
    /// </summary>
    [TestFixture]
    public class NewUnitNumbersTest
    {
        private string databaseFile = null!;

        private TwoUnitsCreatedAtOnce scenario = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-new-unit-numbers-{Guid.NewGuid():N}.db");
            TestDatabaseTemplate.CopyTo(databaseFile);
            scenario = TwoUnitsCreatedAtOnce.OnSqlite(databaseFile);
        }

        [TearDown]
        public async Task RemoveTheDatabase()
        {
            await scenario.DisposeAsync();
            foreach (var file in new[] { databaseFile, $"{databaseFile}-wal", $"{databaseFile}-shm", $"{databaseFile}-journal" })
            {
                File.Delete(file);
            }
        }

        [Test]
        public async Task Two_units_created_at_once_on_two_levels_take_two_different_numbers()
        {
            await scenario.GivenAConnectionThatFillsBothLevelsAndNoUnit();

            var created = await scenario.WhenTwoPeopleCreateAUnitOnEachLevelAtOnce();

            TwoUnitsCreatedAtOnce.ThenTheyTookTwoDifferentNumbers(created);
        }
    }
}
