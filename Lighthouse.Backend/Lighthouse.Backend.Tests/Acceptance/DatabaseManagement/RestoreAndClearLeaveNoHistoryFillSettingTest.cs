using System.IO.Compression;
using System.Security.Cryptography;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using static Lighthouse.Backend.Tests.TestHelpers.TheHistoryFillAsAnEarlierReleaseStoredIt;

namespace Lighthouse.Backend.Tests.Acceptance.DatabaseManagement
{
    /// <summary>
    /// Filling in past days on the over-time charts is no longer a setting. A restored backup and a cleared database end
    /// without it, and without the record an earlier release kept of switching it on once, whatever was stored before.
    /// </summary>
    [TestFixture]
    public class RestoreAndClearLeaveNoHistoryFillSettingTest
    {
        private const string BackupPassword = "chosen by the admin";

        private ServicePortHarness whereTheBackupsAreMade = null!;

        private ServicePortHarness harness = null!;

        // The database a test starts with has no migration history. A real backup has one, and without it the migration
        // after the restore fails and nothing is seeded.
        [OneTimeSetUp]
        public void GivenAnInstallationBuiltByMigrating()
        {
            whereTheBackupsAreMade = ADatabaseOfItsOwn();
            using var scope = whereTheBackupsAreMade.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Database.EnsureDeleted();
            context.Database.Migrate();
        }

        [OneTimeTearDown]
        public void RemoveTheInstallationTheBackupsCameFrom()
        {
            whereTheBackupsAreMade.Dispose();
        }

        [SetUp]
        public void GivenAnInstallation()
        {
            harness = ADatabaseOfItsOwn();
        }

        [TearDown]
        public void RemoveTheInstallation()
        {
            harness.Dispose();
        }

        [TestCase(HowTheLastReleaseLeftTheFill.SwitchedOnByDefault)]
        [TestCase(HowTheLastReleaseLeftTheFill.SwitchedOffByTheAdmin)]
        [TestCase(HowTheLastReleaseLeftTheFill.SwitchedOffBeforeItWasSwitchedOnByDefault)]
        [TestCase(HowTheLastReleaseLeftTheFill.NotYetOffered)]
        public async Task Restoring_a_backup_leaves_no_history_fill_setting_whatever_the_backup_held(HowTheLastReleaseLeftTheFill whatTheBackupHeld)
        {
            using var backup = new MemoryStream(ABackupThatHeldTheFill(whatTheBackupHeld));

            var outcome = await DatabaseManagement().RestoreBackup(backup, BackupPassword);

            Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Completed), outcome.FailureReason);
            ThenNothingIsLeftOfTheHistoryFillSetting();

            await WhenTheInstanceRestarts();

            ThenNothingIsLeftOfTheHistoryFillSetting();
        }

        [Test]
        public async Task Clearing_the_database_leaves_no_history_fill_setting_like_a_new_instance()
        {
            StoreTheFillIn(harness, HowTheLastReleaseLeftTheFill.SwitchedOffByTheAdmin);

            var outcome = await DatabaseManagement().ClearDatabase();

            Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Completed), outcome.FailureReason);
            ThenNothingIsLeftOfTheHistoryFillSetting();
        }

        private byte[] ABackupThatHeldTheFill(HowTheLastReleaseLeftTheFill held)
        {
            StoreTheFillIn(whereTheBackupsAreMade, held);

            using var file = new MemoryStream();
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
            {
                archive.CreateEntryFromFile(whereTheBackupsAreMade.DatabasePath, "lighthouse.db");
            }

            return ReferenceBackupFile.Write(file.ToArray(), BackupPassword);
        }

        private static void StoreTheFillIn(ServicePortHarness database, HowTheLastReleaseLeftTheFill state)
        {
            using var scope = database.NewScope();
            StoreTheFillAs(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), state);
        }

        private IDatabaseManagementService DatabaseManagement()
            => harness.NewScope().ServiceProvider.GetRequiredService<IDatabaseManagementService>();

        private async Task WhenTheInstanceRestarts()
        {
            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private void ThenNothingIsLeftOfTheHistoryFillSetting()
        {
            using var scope = harness.NewScope();
            var offered = scope.ServiceProvider.GetRequiredService<IOptionalFeatureReader>().GetAll().Select(setting => setting.Key).ToList();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().AppSettings.Select(setting => setting.Key).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(offered, Does.Contain(OptionalFeatureKeys.FeatureOrderingKey),
                    "The settings that are always offered are missing, so the absent history fill proves nothing.");
                Assert.That(offered, Does.Not.Contain(TheHistoryFillKey),
                    "The history fill is still offered as a setting. The fill always runs, so there is nothing to switch.");
                Assert.That(stored, Does.Not.Contain(TheRecordOfTheOneTimeSwitchOn),
                    "The record of the one-time switch-on is still stored, though nothing will ever read it again.");
            }
        }

        private static ServicePortHarness ADatabaseOfItsOwn()
        {
            ServicePortHarness? created = null;
            created = new ServicePortHarness(services =>
            {
                services.AddSingleton<IEncryptionKeyRingHolder>(new EncryptionKeyRingHolder(new EncryptionKeyRing(
                    new EncryptionKey("key-test", RandomNumberGenerator.GetBytes(EncryptionKey.MaterialLength)))));
                services.AddScoped<ISeeder, AppSettingSeeder>();
                services.AddScoped<ISeeder, OptionalFeatureSeeder>();
                services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
                services.AddSingleton<IUpdateStatusStore>(provider =>
                    new InProcessUpdateStatusStore(new(), provider.GetRequiredService<ILighthouseClock>()));
                services.AddSingleton<DatabaseMaintenanceGate>();
                services.AddSingleton<DatabaseOperationTracker>();
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddSingleton<IDatabaseManagementProvider>(_ => new SqliteDatabaseManagementProvider(
                    Options.Create(new DatabaseConfiguration { Provider = "Sqlite", ConnectionString = $"Data Source={created!.DatabasePath}" }),
                    NullLogger<SqliteDatabaseManagementProvider>.Instance));
                services.AddSingleton<IDatabaseManagementService, DatabaseManagementService>();
            });
            return created;
        }
    }
}
