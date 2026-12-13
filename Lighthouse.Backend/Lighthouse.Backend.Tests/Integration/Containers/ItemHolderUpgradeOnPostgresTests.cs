using Lighthouse.Backend.Tests.Acceptance.OneKindOfUnit;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The upgrade that gives each item one holder, on Postgres, seeded and read exactly as on SQLite in
    /// <c>OneHolderPerItemTest</c>: two upper units claiming the same items through the previous release's Postgres
    /// migrations, with the items in active and archived Deliveries. The holder fill and the Delivery clean-up are SQL
    /// written per database, so each database needs its own run.
    /// </summary>
    [TestFixture]
    public class ItemHolderUpgradeOnPostgresTests : IntegrationFixture
    {
        private static string TheLastMigrationOfThePreviousRelease => "20261212105220_MoveUnitsIntoOneTable";

        private SharedPostgresContainer postgres = null!;

        private ItemHolderUpgradeScenario scenario = null!;

        [OneTimeSetUp]
        public async Task StartPostgres() => postgres = await SharedPostgresContainer.StartAsync();

        [OneTimeTearDown]
        public async Task StopPostgres() => await postgres.DisposeAsync();

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
            => scenario = ItemHolderUpgradeScenario.OnPostgres(postgres.ConnectionStringToANewDatabase(), TheLastMigrationOfThePreviousRelease);

        [TearDown]
        public async Task ReleaseTheScenario() => await scenario.DisposeAsync();

        [Test]
        public async Task After_the_upgrade_on_Postgres_an_item_two_upper_units_read_belongs_to_the_lower_number_and_leaves_the_others_active_Delivery()
        {
            await scenario.GivenThePreviousReleaseStoredTwoUpperUnitsClaimingTheSameItems();

            await scenario.WhenThisReleaseStartsOnTheDatabase();

            await scenario.ThenEachItemBelongsToTheLowerNumberAndTheNotesSayWhatMoved();
        }
    }
}
