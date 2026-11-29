using System.Data.Common;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// App settings are read by key and written through a named store. On SQLite and on Postgres alike, the
    /// lookup by key must give the single row that filtering all rows by that key gives, nothing for a key no
    /// row holds, the lookup must send its key condition to the database instead of reading the whole table,
    /// and one save must write the added and the changed setting together with any other pending change of
    /// the same unit of work, so the next reader sees all of it.
    /// </summary>
    [TestFixture]
    public class AppSettingStoreParityOnBothProvidersTests : IntegrationFixture
    {
        private const string StoreContract = "Lighthouse.Backend.Modules.OrganisationSetup.Application.IAppSettingStore";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.AppSettingStore";

        private static readonly string[] HeldKeys = ["Test:Interval", "Test:Delay"];

        private static readonly string[] RowsAfterTheSave =
        [
            "Test:Interval=14",
            "Test:Delay=3",
            "Test:Added=first",
        ];

        private static readonly string[] TheOnlyPendingFeature = ["pending-flag"];

        private static readonly string NothingFound = "nothing";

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
        public async Task A_lookup_by_key_gives_the_single_row_that_filtering_all_rows_by_that_key_gives([Values] Database database)
        {
            await using var instance = await GivenTwoAppSettings(database);

            var byKey = HeldKeys.Select(key => instance.Describe(store => store.FindByKey(key))).ToList();
            var byFilter = HeldKeys.Select(instance.DescribeByFilteringAllRows).ToList();

            Assert.That(byKey, Is.EqualTo(byFilter), $"On {database}, a lookup by key gave another row than filtering all rows by that key. The service would then answer differently once it switches to the named store. Make the lookup return the one row with that key, tracked as the old repository returned it.");
        }

        [Test]
        public async Task A_lookup_for_a_key_nobody_holds_gives_nothing([Values] Database database)
        {
            await using var instance = await GivenTwoAppSettings(database);

            var found = instance.Describe(store => store.FindByKey("Test:Nobody"));

            Assert.That(found, Is.EqualTo(NothingFound), $"On {database}, a lookup for a key that no row holds did not answer with nothing. The service would treat an invented row as the setting. Return null for an absent key.");
        }

        [Test]
        public async Task A_lookup_by_key_sends_its_key_condition_to_the_database([Values] Database database)
        {
            await using var instance = await GivenTwoAppSettings(database);

            instance.Describe(store => store.FindByKey("Test:Delay"));

            Assert.That(
                instance.StatementsSent,
                Has.Some.Matches<string>(statement => Regex.IsMatch(statement ?? string.Empty, "WHERE[\\s\\S]*\"Key\"\\s*=", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))),
                $"On {database}, no statement carried a WHERE on the Key column compared with the key, so the lookup read the whole table and filtered it in memory. Every lookup that filters must send its condition to the database. Statements sent: {string.Join(" || ", instance.StatementsSent)}");
        }

        [Test]
        public async Task A_saved_added_and_changed_setting_is_read_back_by_the_next_reader_and_leaves_other_rows_alone([Values] Database database)
        {
            await using var instance = await GivenTwoAppSettings(database);

            instance.ChangeAddAndSaveWithAnotherTablePending();

            Assert.That(
                instance.SettingsAsRead(),
                Is.EqualTo(RowsAfterTheSave),
                $"On {database}, a second reader did not see exactly the saved settings. Saving must write the changed row and the added row and leave the unchanged row as it was.");
        }

        [Test]
        public async Task One_save_also_saves_the_pending_change_of_another_table_in_the_same_unit_of_work([Values] Database database)
        {
            await using var instance = await GivenTwoAppSettings(database);

            instance.ChangeAddAndSaveWithAnotherTablePending();

            Assert.That(
                instance.OptionalFeatureKeysAsRead(),
                Is.EqualTo(TheOnlyPendingFeature),
                $"On {database}, the pending change of another table was not saved by the store's save. The old repository saved the whole unit of work, so a caller that changed two tables relied on one save writing both. Make Save save the scoped context, not only the app settings.");
        }

        private async Task<Instance> GivenTwoAppSettings(Database database)
        {
            var statements = new StatementsSent();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-app-settings-parity-{Guid.NewGuid():N}.db");
            ServiceProvider provider;

            if (database == Database.Sqlite)
            {
                provider = BuildProvider(statements, options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite));
            }
            else
            {
                postgres ??= await SharedPostgresContainer.StartAsync();
                var connectionString = await postgres.ConnectionStringToANewCreatedDatabaseAsync();
                provider = BuildProvider(statements, options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));
            }

            using (var scope = provider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                await context.Database.MigrateAsync();
                context.AppSettings.RemoveRange(context.AppSettings);
                context.OptionalFeatures.RemoveRange(context.OptionalFeatures);
                context.AppSettings.AddRange(
                    new AppSetting { Key = "Test:Interval", Value = "7" },
                    new AppSetting { Key = "Test:Delay", Value = "3" });
                await context.SaveChangesAsync();
            }

            statements.Clear();

            return new Instance(provider, statements, databaseFile);
        }

        private static ServiceProvider BuildProvider(StatementsSent statements, Action<DbContextOptionsBuilder> useDatabase)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
            {
                useDatabase(options);
                options.AddInterceptors(statements);
            });

            return services.BuildServiceProvider();
        }

        private sealed class Instance(ServiceProvider provider, StatementsSent statements, string databaseFile) : IAsyncDisposable
        {
            public IReadOnlyList<string> StatementsSent => statements.Texts;

            public string Describe(Func<Store, object?> read)
            {
                using var scope = provider.CreateScope();
                var found = read(new Store(PortOf(scope)));

                return found is AppSetting setting ? $"{setting.Key}={setting.Value}" : NothingFound;
            }

            public string DescribeByFilteringAllRows(string key)
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var found = context.AppSettings.AsNoTracking().ToList().SingleOrDefault(setting => setting.Key == key);

                return found is null ? NothingFound : $"{found.Key}={found.Value}";
            }

            public void ChangeAddAndSaveWithAnotherTablePending()
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                var interval = (AppSetting)store.FindByKey("Test:Interval")!;
                interval.Value = "14";
                store.Update(interval);
                store.Add(new AppSetting { Key = "Test:Added", Value = "first" });

                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                context.OptionalFeatures.Add(new OptionalFeature { Id = 0, Key = "pending-flag", Name = "Pending flag", Description = "Saved with the settings", Enabled = true });

                store.Save();
            }

            public IReadOnlyList<string> SettingsAsRead()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.AppSettings.AsNoTracking().ToList().OrderBy(setting => setting.Key == "Test:Interval" ? 0 : setting.Key == "Test:Delay" ? 1 : 2).Select(setting => $"{setting.Key}={setting.Value}")];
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
                    Assert.That(contract, Is.Not.Null, $"The port {StoreContract} does not exist yet. App settings must be read and written through a named store; create the contract with the members the service uses: FindByKey, Add, Update and Save.");
                    Assert.That(adapter, Is.Not.Null, $"The adapter {StoreAdapter} does not exist yet. Create the plain adapter over the database context that implements the port.");
                }

                Assert.That(contract!.IsAssignableFrom(adapter), Is.True, $"{StoreAdapter} does not implement {StoreContract}.");

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }
        }

        private sealed class Store(object port)
        {
            public object? FindByKey(string key) => AwaitIfTask(Call(port, "FindByKey", key));

            public void Add(AppSetting setting) => AwaitIfTask(Call(port, "Add", setting));

            public void Update(AppSetting setting) => AwaitIfTask(Call(port, "Update", setting));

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

        private sealed class StatementsSent : DbCommandInterceptor
        {
            private readonly List<string> texts = [];

            public IReadOnlyList<string> Texts => texts;

            public void Clear() => texts.Clear();

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                texts.Add(command.CommandText);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                texts.Add(command.CommandText);
                return ValueTask.FromResult(result);
            }
        }
    }
}
