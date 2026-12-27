using System.Text.Json;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Acceptance.DatabaseManagement
{
    /// <summary>
    /// Two real backup files that a released Lighthouse made on 2026-03-24, one per database. Their password is a secret of
    /// the build, so without it these tests are skipped.
    /// </summary>
    [TestFixture]
    public class BackupsFromMarch2026StillRestoreTest
    {
        private static readonly string FolderOfTheBackups = Path.Combine(
            TestContext.CurrentContext.TestDirectory, "Services", "Implementation", "TestData");

        private string password = null!;

        private InstallationThatShowsWhatARestoreHandsOver installation = null!;

        [SetUp]
        public void GivenThePasswordOfTheBackups()
        {
            var secret = Environment.GetEnvironmentVariable("LighthouseBackupPassword");
            if (string.IsNullOrWhiteSpace(secret))
            {
                Assert.Ignore("The environment variable LighthouseBackupPassword is not set, so the backups of March 2026 cannot be opened.");
            }

            password = secret;
            installation = new InstallationThatShowsWhatARestoreHandsOver();
        }

        [TearDown]
        public void RemoveTheInstallation()
        {
            installation?.Dispose();
        }

        [TestCase("sqlite", "sqlite", ".db")]
        [TestCase("postgres", "postgresql", ".pgdump")]
        public async Task A_backup_from_March_2026_asks_first_and_then_restores(string file, string provider, string databaseExtension)
        {
            var backup = await File.ReadAllBytesAsync(Path.Combine(FolderOfTheBackups, $"Lighthouse_Backup_2026-03-24_{file}.zip"));

            var asked = await installation.Restore(backup, password, UnverifiableBackup.StopRestore);
            var handedOverBeforeTheAnswer = installation.HandedOver;
            var restored = await installation.Restore(backup, password, UnverifiableBackup.Restore);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asked.FailureCode, Is.EqualTo(DatabaseOperationFailure.BackupNotVerifiable), asked.FailureReason);
                Assert.That(handedOverBeforeTheAnswer, Is.Null, "The database was replaced before the administrator agreed.");
                Assert.That(restored.State, Is.EqualTo(DatabaseOperationState.Completed),
                    $"A backup made by a released version no longer restores ({restored.FailureReason}). Keep reading old backups.");
            }

            var handedOver = installation.HandedOver!;
            var manifest = JsonSerializer.Deserialize<Dictionary<string, string>>(handedOver["manifest.json"])!;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(manifest["provider"], Is.EqualTo(provider));
                Assert.That(handedOver.Where(entry => entry.Key.EndsWith(databaseExtension, StringComparison.Ordinal)).Select(entry => entry.Value.Length),
                    Has.Some.GreaterThan(0), "The provider was handed no database to restore.");
            }
        }
    }
}
