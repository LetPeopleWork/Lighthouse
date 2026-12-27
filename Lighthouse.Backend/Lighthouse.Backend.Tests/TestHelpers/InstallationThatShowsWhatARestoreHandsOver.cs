using System.Security.Cryptography;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Database management as the product builds it, except that the files of a restored backup are kept for the test
    /// instead of replacing a database. So a test can restore a backup of any database, or one that holds no real one.
    /// </summary>
    internal sealed class InstallationThatShowsWhatARestoreHandsOver : IDisposable
    {
        private readonly ServicePortHarness harness;

        public InstallationThatShowsWhatARestoreHandsOver()
        {
            harness = new ServicePortHarness(RegisterDatabaseManagement);
        }

        /// <summary>The restored files by name, or null as long as no restore got as far as the database.</summary>
        public Dictionary<string, byte[]>? HandedOver { get; private set; }

        public async Task<DatabaseOperationStatus> Restore(
            byte[] backup, string password, UnverifiableBackup onUnverifiable = UnverifiableBackup.StopRestore)
        {
            using var scope = harness.NewScope();
            using var upload = new MemoryStream(backup);
            return await scope.ServiceProvider.GetRequiredService<IDatabaseManagementService>()
                .RestoreBackup(upload, password, onUnverifiable: onUnverifiable);
        }

        public void Dispose() => harness.Dispose();

        private void RegisterDatabaseManagement(IServiceCollection services)
        {
            services.AddSingleton<IEncryptionKeyRingHolder>(new EncryptionKeyRingHolder(new EncryptionKeyRing(
                new EncryptionKey("key-test", RandomNumberGenerator.GetBytes(EncryptionKey.MaterialLength)))));
            services.AddScoped<ISeeder, TerminologySeeder>();
            services.AddSingleton<IUpdateStatusStore>(provider =>
                new InProcessUpdateStatusStore(new(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddSingleton<DatabaseMaintenanceGate>();
            services.AddSingleton<DatabaseOperationTracker>();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
            services.AddSingleton(AProviderThatKeepsWhatItIsHanded());
            services.AddSingleton<IDatabaseManagementService, DatabaseManagementService>();
        }

        private IDatabaseManagementProvider AProviderThatKeepsWhatItIsHanded()
        {
            var staged = new Mock<IStagedBackup>();
            staged.Setup(backup => backup.OpenConnection()).Returns(() => new SqliteConnection("Data Source=:memory:"));

            var provider = new Mock<IDatabaseManagementProvider>();
            provider.Setup(database => database.StageBackup(It.IsAny<string>())).ReturnsAsync(staged.Object);
            provider.Setup(database => database.RestoreBackup(It.IsAny<string>()))
                .Callback<string>(folder => HandedOver = Directory
                    .GetFiles(folder, "*", SearchOption.AllDirectories)
                    .ToDictionary(path => Path.GetFileName(path), File.ReadAllBytes))
                .Returns(Task.CompletedTask);

            return provider.Object;
        }
    }
}
