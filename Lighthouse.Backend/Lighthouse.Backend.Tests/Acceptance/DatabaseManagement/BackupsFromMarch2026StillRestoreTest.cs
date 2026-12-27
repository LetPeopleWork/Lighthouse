using System.Security.Cryptography;
using System.Text.Json;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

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

        private Dictionary<string, byte[]>? handedToTheProvider;

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GivenThePasswordOfTheBackups()
        {
            var secret = Environment.GetEnvironmentVariable("LighthouseBackupPassword");
            if (string.IsNullOrWhiteSpace(secret))
            {
                Assert.Ignore("The environment variable LighthouseBackupPassword is not set, so the backups of March 2026 cannot be opened.");
            }

            password = secret;
            handedToTheProvider = null;
            harness = new ServicePortHarness(RegisterDatabaseManagementWithAProviderThatShowsWhatItIsHanded);
        }

        [TearDown]
        public void RemoveTheInstallation()
        {
            harness?.Dispose();
        }

        [TestCase("sqlite", "sqlite", ".db")]
        [TestCase("postgres", "postgresql", ".pgdump")]
        public async Task A_backup_from_March_2026_asks_first_and_then_restores(string file, string provider, string databaseExtension)
        {
            var backup = await File.ReadAllBytesAsync(Path.Combine(FolderOfTheBackups, $"Lighthouse_Backup_2026-03-24_{file}.zip"));

            var asked = await Restore(backup, UnverifiableBackup.StopRestore);
            var handedOverBeforeTheAnswer = handedToTheProvider;
            var restored = await Restore(backup, UnverifiableBackup.Restore);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asked.FailureCode, Is.EqualTo(DatabaseOperationFailure.BackupNotVerifiable), asked.FailureReason);
                Assert.That(handedOverBeforeTheAnswer, Is.Null, "The database was replaced before the administrator agreed.");
                Assert.That(restored.State, Is.EqualTo(DatabaseOperationState.Completed),
                    $"A backup made by a released version no longer restores ({restored.FailureReason}). Keep reading old backups.");
            }

            var manifest = JsonSerializer.Deserialize<Dictionary<string, string>>(handedToTheProvider!["manifest.json"])!;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(manifest["provider"], Is.EqualTo(provider));
                Assert.That(handedToTheProvider.Where(entry => entry.Key.EndsWith(databaseExtension, StringComparison.Ordinal)).Select(entry => entry.Value.Length),
                    Has.Some.GreaterThan(0), "The provider was handed no database to restore.");
            }
        }

        private async Task<DatabaseOperationStatus> Restore(byte[] backup, UnverifiableBackup onUnverifiable)
        {
            using var scope = harness.NewScope();
            using var upload = new MemoryStream(backup);
            return await scope.ServiceProvider.GetRequiredService<IDatabaseManagementService>()
                .RestoreBackup(upload, password, onUnverifiable: onUnverifiable);
        }

        private void RegisterDatabaseManagementWithAProviderThatShowsWhatItIsHanded(IServiceCollection services)
        {
            services.AddSingleton<IEncryptionKeyRingHolder>(new EncryptionKeyRingHolder(new EncryptionKeyRing(
                new EncryptionKey("key-test", RandomNumberGenerator.GetBytes(EncryptionKey.MaterialLength)))));
            services.AddScoped<ISeeder, TerminologySeeder>();
            services.AddSingleton<IUpdateStatusStore>(provider =>
                new InProcessUpdateStatusStore(new(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddSingleton<DatabaseMaintenanceGate>();
            services.AddSingleton<DatabaseOperationTracker>();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
            services.AddSingleton(AProviderThatShowsWhatItIsHanded());
            services.AddSingleton<IDatabaseManagementService, DatabaseManagementService>();
        }

        private IDatabaseManagementProvider AProviderThatShowsWhatItIsHanded()
        {
            var staged = new Mock<IStagedBackup>();
            staged.Setup(backup => backup.OpenConnection()).Returns(() => new SqliteConnection("Data Source=:memory:"));

            var provider = new Mock<IDatabaseManagementProvider>();
            provider.Setup(database => database.StageBackup(It.IsAny<string>())).ReturnsAsync(staged.Object);
            provider.Setup(database => database.RestoreBackup(It.IsAny<string>()))
                .Callback<string>(folder => handedToTheProvider = Directory
                    .GetFiles(folder, "*", SearchOption.AllDirectories)
                    .ToDictionary(path => Path.GetFileName(path), File.ReadAllBytes))
                .Returns(Task.CompletedTask);

            return provider.Object;
        }
    }
}
