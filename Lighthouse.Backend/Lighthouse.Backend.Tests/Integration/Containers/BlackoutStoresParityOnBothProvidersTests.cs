using System.Collections;
using System.Data.Common;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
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
    /// Blackout periods and recurring blackout rules are read and written through named stores. On SQLite and
    /// on Postgres alike, each store must read the same rows as the whole table, find a row by its id and
    /// answer nothing for an id no row holds, say whether an id exists, send its id condition to the database,
    /// remove only the row it is asked to remove and nothing at all for an absent id, and read an added row
    /// back with its generated id in the next scope.
    /// </summary>
    [TestFixture]
    public class BlackoutStoresParityOnBothProvidersTests : IntegrationFixture
    {
        private const string Application = "Lighthouse.Backend.Modules.OrganisationSetup.Application";

        private const string Persistence = "Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence";

        private const string NothingFound = "nothing";

        private SharedPostgresContainer? postgres;

        public enum Database
        {
            Sqlite,
            Postgres,
        }

        public enum Table
        {
            BlackoutPeriods,
            RecurringBlackoutRules,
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
        public async Task Reading_all_rows_gives_the_rows_the_table_holds([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            var read = instance.RowsAsReadByTheStore();

            Assert.That(read, Is.EqualTo(instance.RowsAsHeld), $"On {database}, the {table} store did not read the rows the table holds. The services would then answer differently once they switch to the named store. Make GetAll return every row of the table.");
        }

        [Test]
        public async Task A_lookup_by_id_gives_the_row_with_that_id([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            var found = instance.DescribeWhatTheStoreFinds(store => store.FindById(instance.PresentId));

            Assert.That(found, Is.EqualTo(instance.RowHeldUnder(instance.PresentId)), $"On {database}, the {table} store found another row than the one with id {instance.PresentId}. Return the row with that id, tracked as the old repository returned it.");
        }

        [Test]
        public async Task A_lookup_for_an_id_nobody_holds_gives_nothing([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            var found = instance.DescribeWhatTheStoreFinds(store => store.FindById(instance.AbsentId));

            Assert.That(found, Is.EqualTo(NothingFound), $"On {database}, the {table} store answered a row for id {instance.AbsentId} that no row holds. A service would treat an invented row as real. Return null for an absent id.");
        }

        [Test]
        public async Task An_id_that_a_row_holds_exists([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            var exists = instance.Asks(store => store.Exists(instance.PresentId));

            Assert.That(exists, Is.True, $"On {database}, the {table} store said no row holds id {instance.PresentId}, though one does. A delete would then refuse a row that is there. Answer true for a held id.");
        }

        [Test]
        public async Task An_id_that_no_row_holds_does_not_exist([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            var exists = instance.Asks(store => store.Exists(instance.AbsentId));

            Assert.That(exists, Is.False, $"On {database}, the {table} store said a row holds id {instance.AbsentId}, though none does. A delete would then go on with a row that is not there. Answer false for an absent id.");
        }

        [Test]
        public async Task A_lookup_by_id_sends_its_id_condition_to_the_database([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            instance.DescribeWhatTheStoreFinds(store => store.FindById(instance.PresentId));

            Assert.That(
                instance.StatementsSent,
                Has.Some.Matches<string>(IsAnIdFilter),
                $"On {database}, no statement of the {table} lookup carried a WHERE on the Id column compared with the id, so the lookup read the whole table and filtered it in memory. Every lookup that filters must send its condition to the database. Statements sent: {string.Join(" || ", instance.StatementsSent)}");
        }

        [Test]
        public async Task An_existence_check_sends_its_id_condition_to_the_database([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            instance.Asks(store => store.Exists(instance.PresentId));

            Assert.That(
                instance.StatementsSent,
                Has.Some.Matches<string>(IsAnIdFilter),
                $"On {database}, no statement of the {table} existence check carried a WHERE on the Id column compared with the id, so the check read the whole table. Every lookup that filters must send its condition to the database. Statements sent: {string.Join(" || ", instance.StatementsSent)}");
        }

        [Test]
        public async Task Removing_a_row_removes_only_that_row([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            instance.RemoveAndSave(instance.PresentId);

            Assert.That(instance.RowsAsHeldNow(), Is.EqualTo(instance.RowsAsHeld.Where(row => row != instance.RowHeldUnder(instance.PresentId))), $"On {database}, removing id {instance.PresentId} from the {table} store did not leave exactly the other rows. Remove only the row with that id.");
        }

        [Test]
        public async Task Removing_an_id_nobody_holds_leaves_the_table_unchanged([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            instance.RemoveAndSave(instance.AbsentId);

            Assert.That(instance.RowsAsHeldNow(), Is.EqualTo(instance.RowsAsHeld), $"On {database}, removing the absent id {instance.AbsentId} from the {table} store changed the table. Remove of an id that no row holds must change nothing, so it never deletes a neighbour.");
        }

        [Test]
        public async Task An_added_row_is_read_back_with_its_generated_id_in_the_next_scope([Values] Database database, [Values] Table table)
        {
            await using var instance = await GivenThreeRows(database, table);

            instance.AddAndSaveANewRow();

            Assert.That(instance.NewRowAsReadInTheNextScope(), Is.EqualTo(instance.NewRowAsHeldNow()), $"On {database}, a second reader of the {table} did not find the added row under a generated id after the store's save. Add then Save must write the row and give it its id.");
        }

        private static bool IsAnIdFilter(string? statement)
            => Regex.IsMatch(statement ?? string.Empty, "WHERE[\\s\\S]*\"Id\"\\s*=", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        private async Task<Instance> GivenThreeRows(Database database, Table table)
        {
            var statements = new StatementsSent();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-blackout-stores-parity-{Guid.NewGuid():N}.db");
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
                context.BlackoutPeriods.RemoveRange(context.BlackoutPeriods);
                context.RecurringBlackoutRules.RemoveRange(context.RecurringBlackoutRules);
                context.BlackoutPeriods.AddRange(
                    new BlackoutPeriod { Start = new DateOnly(2026, 12, 24), End = new DateOnly(2026, 12, 26), Description = "Christmas" },
                    new BlackoutPeriod { Start = new DateOnly(2027, 1, 1), End = new DateOnly(2027, 1, 1), Description = "New Year" },
                    new BlackoutPeriod { Start = new DateOnly(2027, 4, 5), End = new DateOnly(2027, 4, 9), Description = "Spring break" });
                context.RecurringBlackoutRules.AddRange(
                    new RecurringBlackoutRule { Weekdays = [DayOfWeek.Friday], IntervalWeeks = 1, Start = new DateOnly(2026, 11, 6), End = null, Description = "Every Friday" },
                    new RecurringBlackoutRule { Weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday], IntervalWeeks = 2, Start = new DateOnly(2026, 11, 2), End = new DateOnly(2027, 3, 1), Description = "Alternate early week" },
                    new RecurringBlackoutRule { Weekdays = [DayOfWeek.Wednesday], IntervalWeeks = 4, Start = new DateOnly(2027, 1, 6), End = null, Description = "Monthly Wednesday" });
                await context.SaveChangesAsync();
            }

            statements.Clear();

            return new Instance(provider, statements, databaseFile, table);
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

        private sealed class Instance : IAsyncDisposable
        {
            private readonly ServiceProvider provider;
            private readonly StatementsSent statements;
            private readonly string databaseFile;
            private readonly Table table;

            public Instance(ServiceProvider provider, StatementsSent statements, string databaseFile, Table table)
            {
                this.provider = provider;
                this.statements = statements;
                this.databaseFile = databaseFile;
                this.table = table;

                RowsAsHeld = RowsAsHeldNow();
                var ids = RowsAsHeld.Select(row => int.Parse(row.Split(':')[0])).ToList();
                PresentId = ids[1];
                AbsentId = ids.Max() + 1000;
            }

            public IReadOnlyList<string> RowsAsHeld { get; }

            public int PresentId { get; }

            public int AbsentId { get; }

            public IReadOnlyList<string> StatementsSent => statements.Texts;

            public string RowHeldUnder(int id) => RowsAsHeld.Single(row => row.StartsWith($"{id}:", StringComparison.Ordinal));

            public IReadOnlyList<string> RowsAsReadByTheStore()
            {
                using var scope = provider.CreateScope();
                var rows = (IEnumerable)new Store(PortOf(scope)).GetAll()!;

                return [.. rows.Cast<object>().Select(DescribeRow).Order(StringComparer.Ordinal)];
            }

            public string DescribeWhatTheStoreFinds(Func<Store, object?> read)
            {
                using var scope = provider.CreateScope();

                return DescribeRow(read(new Store(PortOf(scope))));
            }

            public bool Asks(Func<Store, object?> ask)
            {
                using var scope = provider.CreateScope();

                return (bool)ask(new Store(PortOf(scope)))!;
            }

            public void RemoveAndSave(int id)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Remove(id);
                store.Save();
            }

            public void AddAndSaveANewRow()
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Add(NewRow());
                store.Save();
            }

            public string NewRowAsReadInTheNextScope()
            {
                using var scope = provider.CreateScope();
                var rows = (IEnumerable)new Store(PortOf(scope)).GetAll()!;

                return DescribeRow(rows.Cast<object>().Single(IsTheNewRow));
            }

            public string NewRowAsHeldNow()
            {
                var existing = RowsAsHeld.Select(row => row.Split(':')[0]).ToHashSet(StringComparer.Ordinal);

                return RowsAsHeldNow().Single(row => !existing.Contains(row.Split(':')[0]));
            }

            public IReadOnlyList<string> RowsAsHeldNow()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return table == Table.BlackoutPeriods
                    ? [.. context.BlackoutPeriods.AsNoTracking().ToList().Select(DescribeRow).Order(StringComparer.Ordinal)]
                    : [.. context.RecurringBlackoutRules.AsNoTracking().ToList().Select(DescribeRow).Order(StringComparer.Ordinal)];
            }

            public async ValueTask DisposeAsync()
            {
                await provider.DisposeAsync();
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }

            private static string DescribeRow(object? row)
                => row switch
                {
                    BlackoutPeriod period => $"{period.Id}:{period.Description}:{period.Start:yyyy-MM-dd}:{period.End:yyyy-MM-dd}",
                    RecurringBlackoutRule rule => $"{rule.Id}:{rule.Description}:{string.Join(",", rule.Weekdays)}:{rule.IntervalWeeks}:{rule.Start:yyyy-MM-dd}:{rule.End:yyyy-MM-dd}",
                    _ => NothingFound,
                };

            private static bool IsTheNewRow(object row)
                => row is BlackoutPeriod { Description: "Summer party" } or RecurringBlackoutRule { Description: "Every third Thursday" };

            private object NewRow()
                => table == Table.BlackoutPeriods
                    ? new BlackoutPeriod { Start = new DateOnly(2027, 6, 1), End = new DateOnly(2027, 6, 3), Description = "Summer party" }
                    : new RecurringBlackoutRule { Weekdays = [DayOfWeek.Thursday], IntervalWeeks = 3, Start = new DateOnly(2027, 2, 4), End = new DateOnly(2027, 8, 26), Description = "Every third Thursday" };

            private object PortOf(IServiceScope scope)
            {
                var (contractName, adapterName) = table == Table.BlackoutPeriods
                    ? ($"{Application}.IBlackoutPeriodStore", $"{Persistence}.BlackoutPeriodStore")
                    : ($"{Application}.IRecurringBlackoutRuleStore", $"{Persistence}.RecurringBlackoutRuleStore");
                var production = typeof(Team).Assembly;
                var contract = production.GetType(contractName);
                var adapter = production.GetType(adapterName);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(contract, Is.Not.Null, $"The port {contractName} does not exist yet. Blackouts must be read and written through a named store; create the contract with the members the services use: GetAll, FindById, Add, Exists, Remove and Save.");
                    Assert.That(adapter, Is.Not.Null, $"The adapter {adapterName} does not exist yet. Create the plain adapter over the database context that implements the port.");
                }

                Assert.That(contract!.IsAssignableFrom(adapter), Is.True, $"{adapterName} does not implement {contractName}.");

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }
        }

        private sealed class Store(object port)
        {
            public object? GetAll() => AwaitIfTask(Call(port, "GetAll"));

            public object? FindById(int id) => AwaitIfTask(Call(port, "FindById", id));

            public object? Exists(int id) => AwaitIfTask(Call(port, "Exists", id));

            public void Remove(int id) => AwaitIfTask(Call(port, "Remove", id));

            public void Add(object row) => AwaitIfTask(Call(port, "Add", row));

            public void Save() => AwaitIfTask(Call(port, "Save"));

            private static object? Call(object target, string member, params object[] arguments)
            {
                var method = target.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

                Assert.That(method, Is.Not.Null, $"The port {target.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the services use.");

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
