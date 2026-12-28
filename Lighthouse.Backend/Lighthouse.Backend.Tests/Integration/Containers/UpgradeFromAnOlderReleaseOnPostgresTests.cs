using Lighthouse.Backend.Tests.StoredData;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The upgrade of <see cref="UpgradeFromAnOlderReleaseTest"/> on Postgres: the same installation and the same checks,
    /// through the Postgres migrations, which move data with SQL of their own.
    /// </summary>
    [TestFixture]
    public class UpgradeFromAnOlderReleaseOnPostgresTests : IntegrationFixture
    {
        private InstallationOfAnOlderRelease installation = null!;

        [OneTimeSetUp]
        public async Task UpgradeTheInstallation()
            => installation = await InstallationOfAnOlderRelease.UpgradedOnPostgres(await SharedPostgresContainer.NewEmptyDatabaseAsync());

        [OneTimeTearDown]
        public async Task ReleaseTheInstallation()
        {
            if (installation is not null)
            {
                await installation.DisposeAsync();
            }
        }

        [TestCaseSource(typeof(ChecksAfterTheUpgrade), nameof(ChecksAfterTheUpgrade.Names))]
        public Task After_the_upgrade_on_Postgres(string check) => ChecksAfterTheUpgrade.Verify(check, installation);
    }
}
