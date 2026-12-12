using Lighthouse.Backend.Tests.StoredData;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The upgrade to one units table on Postgres, seeded and compared exactly as on SQLite in <c>UnitsTableUpgradeTest</c>:
    /// the same installation built through the previous release's Postgres migrations, the same references compared
    /// with the kept Teams and Portfolios tables, and the same two writers adding units at once.
    /// </summary>
    [TestFixture]
    public class UnitsTableUpgradeOnPostgresTests : IntegrationFixture
    {
        private static string TheLastMigrationOfThePreviousRelease => "20261212062110_AddLevelIdToUnitRows";

        private SharedPostgresContainer postgres = null!;

        private UnitsUpgradeScenario scenario = null!;

        [OneTimeSetUp]
        public async Task StartPostgres() => postgres = await SharedPostgresContainer.StartAsync();

        [OneTimeTearDown]
        public async Task StopPostgres() => await postgres.DisposeAsync();

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
            => scenario = UnitsUpgradeScenario.OnPostgres(postgres.ConnectionStringToANewDatabase(), TheLastMigrationOfThePreviousRelease);

        [TearDown]
        public async Task ReleaseTheScenario() => await scenario.DisposeAsync();

        [Test]
        public async Task After_the_upgrade_on_Postgres_every_Team_and_Portfolio_and_everything_that_named_one_still_names_the_same_unit()
        {
            await scenario.GivenThePreviousReleaseStoredTeamsPortfoliosAndEverythingThatNamesThem();

            await scenario.WhenThisReleaseStartsOnTheDatabase();

            using (Assert.EnterMultipleScope())
            {
                await scenario.ThenEveryTeamAndPortfolioIsAUnitOnItsLevelWithItsNameAndSettings();
                await scenario.ThenEveryStoredReferenceNamesTheSameUnitAndNothingDangles();
                await scenario.ThenEachUnitsRefreshStateIsKeptInARecordOfItsOwn();
            }
        }

        [Test]
        public async Task A_Team_and_a_Portfolio_created_at_once_after_the_upgrade_on_Postgres_take_two_numbers_no_row_ever_named()
        {
            await scenario.GivenThePreviousReleaseStoredTeamsPortfoliosAndEverythingThatNamesThem();
            await scenario.GivenThisReleaseStartedOnTheDatabase();

            var created = await scenario.WhenTwoPeopleCreateATeamAndAPortfolioAtOnce();

            scenario.ThenTheNewUnitsTakeTwoDifferentNumbersAboveEveryNumberAnyRowEverNamed(created);
        }
    }
}
