using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.Licensing.Adapters.Persistence;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The licence is read and written through a named store. On SQLite and on Postgres alike, the current
    /// licence must be the row that taking the first of all rows gives and nothing for an empty table, an
    /// added licence must be read back by the next reader once saved, a removed licence must be gone once
    /// saved, and one save must write any other pending change of the same unit of work.
    /// </summary>
    [TestFixture]
    public class LicenseStoreParityOnBothProvidersTests : IntegrationFixture
    {
        private const string StoreContract = "Lighthouse.Backend.Modules.Licensing.Application.ILicenseStore";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.Licensing.Adapters.Persistence.LicenseStore";

        private const string NothingFound = "nothing";

        private static readonly string[] TheOnlyPendingFeature = ["pending-flag"];

        private static readonly string[] NoLicence = [];

        private SharedPostgresContainer? postgres;

        public enum Database
        {
            Sqlite,
            Postgres,
        }

        [OneTimeTearDown]
        public async Task StopPostgres()
        {
            if (postgres is not null)
            {
                await postgres.DisposeAsync();
            }
        }

        [Test]
        public async Task The_current_licence_is_the_row_that_taking_the_first_of_all_rows_gives([Values] Database database)
        {
            await using var instance = await GivenTheStoredLicence(database);

            var current = instance.Describe(store => store.Current());
            var firstOfAllRows = instance.DescribeTheFirstOfAllRows();

            Assert.That(current, Is.EqualTo(firstOfAllRows), $"On {database}, the current licence was another row than the first of all rows. The licence service would then answer differently once it switches to the named store. Return the first row, tracked as the old repository returned it.");
        }

        [Test]
        public async Task The_current_licence_of_an_empty_table_is_nothing([Values] Database database)
        {
            await using var instance = await GivenNoLicence(database);

            var current = instance.Describe(store => store.Current());

            Assert.That(current, Is.EqualTo(NothingFound), $"On {database}, the current licence of an empty table was not nothing. The service would treat an invented row as a licence, or fail before it could say that none is imported. Return null when the table holds no row.");
        }

        [Test]
        public async Task An_added_licence_is_read_back_by_the_next_reader_once_saved([Values] Database database)
        {
            await using var instance = await GivenNoLicence(database);

            instance.AddAndSave(AnImportedLicence());

            Assert.That(
                instance.LicencesAsRead(),
                Is.EqualTo(new[] { Describe(AnImportedLicence()) }),
                $"On {database}, a second reader did not see exactly the saved licence. Saving must write the added row with every field the licence carries.");
        }

        [Test]
        public async Task A_changed_current_licence_is_read_back_by_the_next_reader_once_saved([Values] Database database)
        {
            await using var instance = await GivenTheStoredLicence(database);

            instance.OverwriteCurrentAndSave(AnotherImportedLicence());

            Assert.That(
                instance.LicencesAsRead(),
                Is.EqualTo(new[] { Describe(AnotherImportedLicence()) }),
                $"On {database}, a third reader did not see exactly one licence carrying the new fields after the current licence was overwritten and saved. Importing over a stored licence would then keep the old licence or add a second row. Current must return the tracked row, so that Save writes its changed fields.");
        }

        [Test]
        public async Task Importing_a_second_licence_over_the_stored_one_leaves_one_row_with_the_imported_fields([Values] Database database)
        {
            await using var instance = await GivenTheStoredLicence(database);

            var imported = await instance.ImportThroughTheLicenseService(AnotherLicenceFile());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(imported, Is.Not.Null, $"On {database}, importing a verified second licence was refused. The licence service must accept a verified licence even when another one is stored.");
                Assert.That(
                    instance.LicencesAsRead(),
                    Is.EqualTo(new[] { Describe(AnotherImportedLicence()) }),
                    $"On {database}, a new reader did not see exactly one licence carrying the imported fields after importing over a stored licence. The import would then keep the old licence or add a second row. Overwrite the stored licence and save once.");
            }
        }

        [Test]
        public async Task A_removed_licence_is_gone_for_the_next_reader_once_saved([Values] Database database)
        {
            await using var instance = await GivenTheStoredLicence(database);

            instance.RemoveAndSave(1);

            Assert.That(instance.LicencesAsRead(), Is.EqualTo(NoLicence), $"On {database}, the licence was still there after removing it by its id and saving. The next reader would still treat the instance as licensed. Remove must mark the row with that id for deletion, and Save must write it.");
        }

        [Test]
        public async Task One_save_also_saves_the_pending_change_of_another_table_in_the_same_unit_of_work([Values] Database database)
        {
            await using var instance = await GivenNoLicence(database);

            instance.AddAndSaveWithAnotherTablePending(AnImportedLicence());

            Assert.That(
                instance.OptionalFeatureKeysAsRead(),
                Is.EqualTo(TheOnlyPendingFeature),
                $"On {database}, the pending change of another table was not saved by the store's save. The old repository saved the whole unit of work, so a caller that changed two tables relied on one save writing both. Make Save save the scoped context, not only the licence.");
        }

        private static LicenseInformation AnImportedLicence() => new()
        {
            Name = "Ada Lovelace",
            Email = "ada@example.com",
            Organization = "Analytical Engines Ltd",
            ExpiryDate = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc),
            ValidFrom = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
            LicenseNumber = "LH-0042",
            Signature = "c2lnbmF0dXJl",
        };

        private static LicenseInformation AnotherImportedLicence() => new()
        {
            Name = "Grace Hopper",
            Email = "grace@example.com",
            Organization = "Compiler Works Inc",
            ExpiryDate = new DateTime(2028, 1, 31, 0, 0, 0, DateTimeKind.Utc),
            ValidFrom = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            LicenseNumber = "LH-0099",
            Signature = "b3RoZXJzaWc=",
        };

        private static string AnotherLicenceFile() => """
            {
              "license": {
                "name": "Grace Hopper",
                "email": "grace@example.com",
                "organization": "Compiler Works Inc",
                "expiry": "2028-01-31T00:00:00Z",
                "valid_from": "2027-02-01T00:00:00Z",
                "license_number": "LH-0099"
              },
              "signature": "b3RoZXJzaWc="
            }
            """;

        private static string Describe(LicenseInformation licence)
            => $"{licence.Name}|{licence.Email}|{licence.Organization}|{licence.ExpiryDate:yyyy-MM-dd}|{licence.ValidFrom:yyyy-MM-dd}|{licence.LicenseNumber}|{licence.Signature}";

        private Task<Instance> GivenTheStoredLicence(Database database) => Given(database, AnImportedLicence());

        private Task<Instance> GivenNoLicence(Database database) => Given(database, null);

        private async Task<Instance> Given(Database database, LicenseInformation? stored)
        {
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-licence-parity-{Guid.NewGuid():N}.db");
            ServiceProvider provider;

            if (database == Database.Sqlite)
            {
                provider = BuildProvider(options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite));
            }
            else
            {
                postgres ??= await SharedPostgresContainer.StartAsync();
                var connectionString = await postgres.ConnectionStringToANewCreatedDatabaseAsync();
                provider = BuildProvider(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));
            }

            using (var scope = provider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                await context.Database.MigrateAsync();
                context.LicenseInformation.RemoveRange(context.LicenseInformation);
                context.OptionalFeatures.RemoveRange(context.OptionalFeatures);
                if (stored is not null)
                {
                    context.LicenseInformation.Add(stored);
                }

                await context.SaveChangesAsync();
            }

            return new Instance(provider, databaseFile);
        }

        private static ServiceProvider BuildProvider(Action<DbContextOptionsBuilder> useDatabase)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(useDatabase);

            return services.BuildServiceProvider();
        }

        private sealed class Instance(ServiceProvider provider, string databaseFile) : IAsyncDisposable
        {
            public string Describe(Func<Store, object?> read)
            {
                using var scope = provider.CreateScope();
                var found = read(new Store(PortOf(scope)));

                return found is LicenseInformation licence ? LicenseStoreParityOnBothProvidersTests.Describe(licence) : NothingFound;
            }

            public string DescribeTheFirstOfAllRows()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var found = context.LicenseInformation.AsNoTracking().ToList().FirstOrDefault();

                return found is null ? NothingFound : LicenseStoreParityOnBothProvidersTests.Describe(found);
            }

            public void AddAndSave(LicenseInformation licence)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Add(licence);
                store.Save();
            }

            public void OverwriteCurrentAndSave(LicenseInformation imported)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                var current = (LicenseInformation)store.Current()!;
                current.Name = imported.Name;
                current.Email = imported.Email;
                current.LicenseNumber = imported.LicenseNumber;
                current.Organization = imported.Organization;
                current.ExpiryDate = imported.ExpiryDate;
                current.ValidFrom = imported.ValidFrom;
                current.Signature = imported.Signature;

                store.Save();
            }

            public async Task<LicenseInformation?> ImportThroughTheLicenseService(string licenceFile)
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var verifier = new Mock<ILicenseVerifier>();
                verifier.Setup(v => v.VerifyLicense(It.IsAny<LicenseInformation>())).Returns(true);
                var service = new LicenseService(
                    NullLogger<LicenseService>.Instance,
                    new LicenseStore(context),
                    verifier.Object,
                    new FakeLighthouseClock(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)));

                return await service.ImportLicense(licenceFile);
            }

            public void RemoveAndSave(int id)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Remove(id);
                store.Save();
            }

            public void AddAndSaveWithAnotherTablePending(LicenseInformation licence)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Add(licence);

                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                context.OptionalFeatures.Add(new OptionalFeature { Id = 0, Key = "pending-flag", Name = "Pending flag", Description = "Saved with the licence", Enabled = true });

                store.Save();
            }

            public IReadOnlyList<string> LicencesAsRead()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.LicenseInformation.AsNoTracking().ToList().Select(LicenseStoreParityOnBothProvidersTests.Describe)];
            }

            public IReadOnlyList<string> OptionalFeatureKeysAsRead()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.OptionalFeatures.AsNoTracking().ToList().Select(feature => feature.Key)];
            }

            public async ValueTask DisposeAsync()
            {
                await provider.DisposeAsync();
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }

            private static object PortOf(IServiceScope scope)
            {
                var production = typeof(Team).Assembly;
                var contract = production.GetType(StoreContract);
                var adapter = production.GetType(StoreAdapter);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(contract, Is.Not.Null, $"The port {StoreContract} does not exist yet. The licence must be read and written through a named store; create the contract with the members the service uses: Current, Add, Remove and Save.");
                    Assert.That(adapter, Is.Not.Null, $"The adapter {StoreAdapter} does not exist yet. Create the plain adapter over the database context that implements the port.");
                }

                Assert.That(contract!.IsAssignableFrom(adapter), Is.True, $"{StoreAdapter} does not implement {StoreContract}.");

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }
        }

        private sealed class Store(object port)
        {
            public object? Current() => AwaitIfTask(Call(port, "Current"));

            public void Add(LicenseInformation licence) => AwaitIfTask(Call(port, "Add", licence));

            public void Remove(int id) => AwaitIfTask(Call(port, "Remove", id));

            public void Save() => AwaitIfTask(Call(port, "Save"));

            private static object? Call(object target, string member, params object[] arguments)
            {
                var method = target.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

                Assert.That(method, Is.Not.Null, $"The port {target.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the service uses.");

                return method!.Invoke(target, arguments);
            }

            private static object? AwaitIfTask(object? result)
            {
                if (result is not Task task)
                {
                    return result;
                }

                task.GetAwaiter().GetResult();

                return task.GetType().IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
            }
        }
    }
}
