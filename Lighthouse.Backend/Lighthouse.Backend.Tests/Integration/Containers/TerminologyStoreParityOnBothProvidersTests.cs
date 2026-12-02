using System.Data.Common;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// Terminology rows are read through a named store. On SQLite and on Postgres alike, the lookup by key must
    /// give the single row that filtering all rows by that key gives, the lookup must send its key condition to
    /// the database instead of reading the whole table, and the list of all rows must come in Id order whatever
    /// the order the rows were inserted in.
    /// </summary>
    [TestFixture]
    public class TerminologyStoreParityOnBothProvidersTests : IntegrationFixture
    {
        private static readonly string[] HeldKeys = ["feature", "team"];

        private static readonly string[] KeysInIdOrder = ["team", "teams", "feature"];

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
            await using var instance = await GivenTerminologyRowsInsertedOutOfIdOrder(database);

            var byKey = HeldKeys.Select(key => instance.Describe(store => store.FindByKey(key))).ToList();
            var byFilter = HeldKeys.Select(instance.DescribeByFilteringAllRows).ToList();

            Assert.That(byKey, Is.EqualTo(byFilter), $"On {database}, a lookup by key gave another row than filtering all rows by that key. The service would then answer differently once it switches to the named store. Make the lookup return the one row with that key, tracked as the old repository returned it.");
        }

        [Test]
        public async Task A_lookup_by_key_sends_its_key_condition_to_the_database([Values] Database database)
        {
            await using var instance = await GivenTerminologyRowsInsertedOutOfIdOrder(database);

            instance.Describe(store => store.FindByKey("team"));

            Assert.That(
                instance.StatementsSent,
                Has.Some.Matches<string>(statement => Regex.IsMatch(statement ?? string.Empty, "WHERE[\\s\\S]*\"Key\"\\s*=", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))),
                $"On {database}, no statement carried a WHERE on the Key column compared with the key, so the lookup read the whole table and filtered it in memory. Every lookup that filters must send its condition to the database. Statements sent: {string.Join(" || ", instance.StatementsSent)}");
        }

        [Test]
        public async Task All_rows_come_in_Id_order_whatever_the_order_they_were_inserted_in([Values] Database database)
        {
            await using var instance = await GivenTerminologyRowsInsertedOutOfIdOrder(database);

            var keys = instance.KeysOfAllRows();

            Assert.That(keys, Is.EqualTo(KeysInIdOrder), $"On {database}, the list of all rows was not in Id order. The terminology answer is ordered by Id, so a screen would list the words in another order. Order the list by Id in the database.");
        }

        private async Task<Instance> GivenTerminologyRowsInsertedOutOfIdOrder(Database database)
        {
            var statements = new StatementsSent();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-terminology-parity-{Guid.NewGuid():N}.db");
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
                context.TerminologyEntries.RemoveRange(context.TerminologyEntries);
                await context.SaveChangesAsync();
                context.TerminologyEntries.Add(Row(3, "feature", "Feature"));
                await context.SaveChangesAsync();
                context.TerminologyEntries.Add(Row(1, "team", "Team"));
                await context.SaveChangesAsync();
                context.TerminologyEntries.Add(Row(2, "teams", "Teams"));
                await context.SaveChangesAsync();
            }

            statements.Clear();

            return new Instance(provider, statements, databaseFile);
        }

        private static TerminologyEntry Row(int id, string key, string defaultValue)
            => new() { Id = id, Key = key, Description = $"The word {key}", DefaultValue = defaultValue, Value = string.Empty };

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

            public string Describe(Func<TerminologyStoreTest.StoreUnderTest, TerminologyEntry?> read)
            {
                using var scope = provider.CreateScope();
                var found = read(TerminologyStoreTest.StoreUnderTest.In(scope));

                return found is null ? NothingFound : $"{found.Id}:{found.Key}={found.Value}";
            }

            public string DescribeByFilteringAllRows(string key)
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var found = context.TerminologyEntries.AsNoTracking().ToList().SingleOrDefault(row => row.Key == key);

                return found is null ? NothingFound : $"{found.Id}:{found.Key}={found.Value}";
            }

            public IReadOnlyList<string> KeysOfAllRows()
            {
                using var scope = provider.CreateScope();

                return [.. TerminologyStoreTest.StoreUnderTest.In(scope).AllById().Select(row => row.Key)];
            }

            public async ValueTask DisposeAsync()
            {
                await provider.DisposeAsync();
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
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
