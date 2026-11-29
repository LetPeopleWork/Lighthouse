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
    /// Optional features are read by key and saved through named ports. On SQLite and on Postgres alike, the
    /// lookup by key must give the single row that filtering all rows by that key gives, rows that all carry the
    /// same Id must stay apart by their key, the lookup must send its key condition to the database instead of
    /// reading the whole table, and a change that is saved must be read back by the next reader.
    /// </summary>
    [TestFixture]
    public class OptionalFeatureReadsParityOnBothProvidersTests : IntegrationFixture
    {
        private const string ReaderContract = "Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOptionalFeatureReader";

        private const string StoreContract = "Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures.IOptionalFeatureStore";

        private const string ReaderAdapter = "Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.OptionalFeatureReader";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.OptionalFeatureStore";

        private static readonly string[] HeldKeys = ["dependency-view", "burndown-preview", "usage-data"];

        private static readonly string[] RowsAfterTheBurndownPreviewIsSwitchedOn =
        [
            "dependency-view|Dependency view|enabled=True",
            "burndown-preview|Burndown preview|enabled=True",
            "usage-data|Usage data|enabled=True",
        ];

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
            await using var instance = await GivenThreeOptionalFeaturesThatAllCarryIdZero(database);

            var byKey = HeldKeys.Select(key => instance.Describe(reader => reader.FindByKey(key))).ToList();
            var byFilter = HeldKeys.Select(key => instance.Describe(reader => reader.GetAll().SingleOrDefault(feature => feature.Key == key))).ToList();

            Assert.That(byKey, Is.EqualTo(byFilter), $"On {database}, a lookup by key gave another row than filtering all rows by that key. The callers would then answer differently once they switch to the named reader. Make the lookup return the one row with that key, tracked as the old repository returned it.");
        }

        [Test]
        public async Task A_lookup_for_a_key_nobody_holds_gives_nothing([Values] Database database)
        {
            await using var instance = await GivenThreeOptionalFeaturesThatAllCarryIdZero(database);

            var found = instance.Describe(reader => reader.FindByKey("key-nobody-holds"));

            Assert.That(found, Is.EqualTo(NothingFound), $"On {database}, a lookup for a key that no row holds did not answer with nothing. A caller would treat an invented row as the feature. Return null for an absent key.");
        }

        [Test]
        public async Task Rows_that_all_carry_id_zero_are_told_apart_by_their_key([Values] Database database)
        {
            await using var instance = await GivenThreeOptionalFeaturesThatAllCarryIdZero(database);

            var burndown = instance.Describe(reader => reader.FindByKey("burndown-preview"));
            var usage = instance.Describe(reader => reader.FindByKey("usage-data"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(burndown, Is.EqualTo("burndown-preview|Burndown preview|enabled=False"), $"On {database}, the lookup for 'burndown-preview' gave another row, so rows with the same Id are being mixed up.");
                Assert.That(usage, Is.EqualTo("usage-data|Usage data|enabled=True"), $"On {database}, the lookup for 'usage-data' gave another row, so rows with the same Id are being mixed up.");
            }
        }

        [Test]
        public async Task A_lookup_by_key_sends_its_key_condition_to_the_database([Values] Database database)
        {
            await using var instance = await GivenThreeOptionalFeaturesThatAllCarryIdZero(database);

            instance.Describe(reader => reader.FindByKey("usage-data"));

            Assert.That(
                instance.StatementsSent,
                Has.Some.Matches<string>(statement => Regex.IsMatch(statement ?? string.Empty, @"WHERE[\s\S]*\bKey\b", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))),
                $"On {database}, no statement carried a WHERE on Key, so the lookup read the whole table and filtered it in memory. Every lookup that filters must send its condition to the database. Statements sent: {string.Join(" || ", instance.StatementsSent)}");
        }

        [Test]
        public async Task A_saved_change_is_read_back_by_the_next_reader_and_leaves_other_rows_alone([Values] Database database)
        {
            await using var instance = await GivenThreeOptionalFeaturesThatAllCarryIdZero(database);

            instance.SaveFlippedEnabledOf("burndown-preview");

            var afterwards = HeldKeys.Select(key => instance.Describe(reader => reader.FindByKey(key))).ToList();
            Assert.That(
                afterwards,
                Is.EqualTo(RowsAfterTheBurndownPreviewIsSwitchedOn),
                $"On {database}, a second reader did not see exactly the change that was saved. Saving must write the changed row once and leave the other rows as they were.");
        }

        private async Task<Instance> GivenThreeOptionalFeaturesThatAllCarryIdZero(Database database)
        {
            var statements = new StatementsSent();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-optional-features-parity-{Guid.NewGuid():N}.db");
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
                context.OptionalFeatures.RemoveRange(context.OptionalFeatures);
                context.OptionalFeatures.AddRange(
                    new OptionalFeature { Id = 0, Key = "dependency-view", Name = "Dependency view", Description = "Shows dependencies", Enabled = true },
                    new OptionalFeature { Id = 0, Key = "burndown-preview", Name = "Burndown preview", Description = "Shows burndown", Enabled = false, IsPreview = true },
                    new OptionalFeature { Id = 0, Key = "usage-data", Name = "Usage data", Description = "Opt-in usage data", Enabled = true });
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

            public string Describe(Func<Reader, object?> read)
            {
                using var scope = provider.CreateScope();
                var found = read(new Reader(PortOf(scope, ReaderContract, ReaderAdapter)));

                return found is OptionalFeature feature ? $"{feature.Key}|{feature.Name}|enabled={feature.Enabled}" : NothingFound;
            }

            public void SaveFlippedEnabledOf(string key)
            {
                using var firstScope = provider.CreateScope();
                var reader = new Reader(PortOf(firstScope, ReaderContract, ReaderAdapter));
                var row = (OptionalFeature)reader.FindByKey(key)!;
                row.Enabled = !row.Enabled;

                var store = PortOf(firstScope, StoreContract, StoreAdapter);
                AwaitIfTask(Call(store, "Save", row));
            }

            public async ValueTask DisposeAsync()
            {
                await provider.DisposeAsync();
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }

            private static object PortOf(IServiceScope scope, string contractName, string adapterName)
            {
                var production = typeof(Team).Assembly;
                var contract = production.GetType(contractName);
                var adapter = production.GetType(adapterName);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(contract, Is.Not.Null, $"The port {contractName} does not exist yet. Optional features must be read and written through a named port; create the contract with the members the callers use.");
                    Assert.That(adapter, Is.Not.Null, $"The adapter {adapterName} does not exist yet. Create the plain adapter over the database context that implements the port.");
                }

                Assert.That(contract!.IsAssignableFrom(adapter), Is.True, $"{adapterName} does not implement {contractName}.");

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }
        }

        private sealed class Reader(object port)
        {
            public object? FindByKey(string key) => AwaitIfTask(Call(port, "FindByKey", key));

            public IEnumerable<OptionalFeature> GetAll() => ((System.Collections.IEnumerable)AwaitIfTask(Call(port, "GetAll"))!).Cast<OptionalFeature>();
        }

        private static object? Call(object target, string member, params object[] arguments)
        {
            var method = target.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

            Assert.That(method, Is.Not.Null, $"The port {target.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the callers use.");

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
