using Lighthouse.Backend.Tests.StoredData;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The scenario of <c>NewUnitNumbersTest</c> on Postgres: there the second writer waits for the row of the counter,
    /// on SQLite for the whole database.
    /// </summary>
    [TestFixture]
    public class NewUnitNumbersOnPostgresTests : IntegrationFixture
    {
        private TwoUnitsCreatedAtOnce scenario = null!;

        [SetUp]
        public async Task GiveTheScenarioItsOwnDatabase()
            => scenario = TwoUnitsCreatedAtOnce.OnPostgres(await SharedPostgresContainer.NewMigratedDatabaseAsync());

        [TearDown]
        public async Task ReleaseTheScenario() => await scenario.DisposeAsync();

        [Test]
        public async Task Two_units_created_at_once_on_two_levels_take_two_different_numbers_on_Postgres()
        {
            await scenario.GivenAConnectionThatFillsBothLevelsAndNoUnit();

            var created = await scenario.WhenTwoPeopleCreateAUnitOnEachLevelAtOnce();

            TwoUnitsCreatedAtOnce.ThenTheyTookTwoDifferentNumbers(created);
        }
    }
}
