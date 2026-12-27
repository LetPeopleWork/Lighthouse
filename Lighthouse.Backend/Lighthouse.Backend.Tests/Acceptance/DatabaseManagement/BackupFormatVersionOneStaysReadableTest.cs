using System.Security.Cryptography;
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
    /// Backups outlive the version that made them. This one was made once by the product when the format was new, and every
    /// later version has to open it. Never make it again: a change that needs that would lock administrators out of their backups.
    /// </summary>
    [TestFixture]
    public class BackupFormatVersionOneStaysReadableTest
    {
        private const string Password = "kept since format version 1";

        private const string DatabaseInTheBackup = "the database as it was when this backup was made";

        private const string KeptBackup =
            "TGlnaHRob3VzZUJhY2t1cAEBAAknwF730Lam3oulGZjvRM2i6HnWfwU8c7AygCTFA1NBT3Bv8jIPb7aTdYDtbeUQAKLHK1kwongBpY45bWHKm79ykrUonMdg" +
            "c5L0/wzUyZQO+Z9h1VC7iB1nagFH9spaoBl7OA/9Kv2pCRrR7P5TIKlMttbwBzvGBA07BWaU4Fv9LxhntZrw2aRZm3X2svMvOXF/OpoDJJz7w6jI1DjvpmGb" +
            "pv/Z+tvIQfGntlrDvCufdwDM8S0ZXoIYv1hucnWipkvEjCHngf1qIQts0zUQUiWzcEsGKad0k6AvoND7sdYVK3dETlwpAAfwi79370Ijvxmw3VTowRRdFnxu" +
            "6yWzw7DVxhXd+ZbApIJDKEf8Q88gN39quI6i7uxeVtPnff4Gs5EjCTJ4WauyxuqnNucMJ23bZxyG+sk7Vg14QK4Z/l5qO9WaX39z8mQsGB3kj4jJ/kPgAdXw" +
            "HU9TXQ3IPieZN8VI+gxbyP49AFxt80VXa5WFct92rgmygvvt7aZxycWGRqAfByuIpEQlu/ARkwIgfwMO2NpI69X8FjiusCyYqcW3rwXT1NiVV6Cwu9wXe2N4" +
            "ORtirAOfcEwD9rWj6Afsk7JiiE1sOhWYk1lhdzhWVVuacvw=";

        private string? restoredDatabase;

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnInstallation()
        {
            restoredDatabase = null;
            harness = new ServicePortHarness(RegisterDatabaseManagementWithAProviderThatShowsWhatItIsHanded);
        }

        [TearDown]
        public void RemoveTheInstallation()
        {
            harness.Dispose();
        }

        [Test]
        public async Task A_backup_kept_since_the_format_was_new_restores_with_its_password()
        {
            using var upload = new MemoryStream(Convert.FromBase64String(KeptBackup));

            var outcome = await DatabaseManagement().RestoreBackup(upload, Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Completed),
                    $"A backup of format version 1 no longer restores ({outcome.FailureReason}). Keep reading that format, whatever new backups look like.");
                Assert.That(restoredDatabase, Is.EqualTo(DatabaseInTheBackup));
            }
        }

        private IDatabaseManagementService DatabaseManagement()
            => harness.NewScope().ServiceProvider.GetRequiredService<IDatabaseManagementService>();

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
                .Returns<string>(async folder => restoredDatabase = await File.ReadAllTextAsync(Path.Combine(folder, "lighthouse.db")));

            return provider.Object;
        }
    }
}
