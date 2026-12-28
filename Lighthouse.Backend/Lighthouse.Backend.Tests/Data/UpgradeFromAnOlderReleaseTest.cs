namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A filled installation of an older release is upgraded to the newest version on SQLite, and its data is still there.
    /// The upgrade runs once; each check only reads. The same checks run on Postgres in
    /// <c>UpgradeFromAnOlderReleaseOnPostgresTests</c>, because many migrations are written per database.
    /// </summary>
    [TestFixture]
    public class UpgradeFromAnOlderReleaseTest
    {
        private string databaseFile = null!;

        private InstallationOfAnOlderRelease installation = null!;

        [OneTimeSetUp]
        public async Task UpgradeTheInstallation()
        {
            databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-upgrade-{Guid.NewGuid():N}.db");
            installation = await InstallationOfAnOlderRelease.UpgradedOnSqlite(databaseFile);
        }

        [OneTimeTearDown]
        public async Task RemoveTheDatabase()
        {
            if (installation is not null)
            {
                await installation.DisposeAsync();
            }

            foreach (var file in new[] { databaseFile, $"{databaseFile}-wal", $"{databaseFile}-shm", $"{databaseFile}-journal" })
            {
                File.Delete(file);
            }
        }

        [TestCaseSource(typeof(ChecksAfterTheUpgrade), nameof(ChecksAfterTheUpgrade.Names))]
        public Task After_the_upgrade_on_SQLite(string check) => ChecksAfterTheUpgrade.Verify(check, installation);
    }
}
