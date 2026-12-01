using System.Data.Common;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The refresh log is read and written through a named store. On SQLite and on Postgres alike, the history of
    /// one entity must list its rows newest first with equal times told apart by the higher id, the same rows
    /// must come back as a set from the unordered read, both reads must send their condition to the database,
    /// the whole-table read must give every row, one save must write the pending change of another table too,
    /// an added entry must be read back with its findings, a removed entry must be gone with its neighbours
    /// kept, and the refresh log service must prune by that history: the newest rows plus the newest row with
    /// findings stay, the rest of that entity goes and nothing else.
    /// </summary>
    [TestFixture]
    public class RefreshLogStoreParityOnBothProvidersTests : IntegrationFixture
    {
        private const string StoreContract = "Lighthouse.Backend.Modules.WorkItems.Application.IRefreshLogStore";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence.RefreshLogStore";

        private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

        private static readonly string[] TheOnlyPendingFeature = ["pending-flag"];

        private static readonly string[] NoRows = [];

        private static readonly string[] HistoryOfTeamOne = ["team1-newest", "team1-tie-second", "team1-tie-first", "team1-oldest"];
        private static readonly string[] EveryStoredRow = ["team1-oldest", "team1-tie-first", "team1-newest", "team1-tie-second", "team2-only", "portfolio1-only"];
        private static readonly string[] TheEntryWithFindingsAsDescribed = [Describe(AnEntryWithFindings())];
        private static readonly string[] RowsLeftAfterTheRemoval = ["team1-oldest", "team1-tie-first", "team1-tie-second", "team2-only", "portfolio1-only"];
        private static readonly string[] TheNewEntryAndTheLaterOfTheTie = ["newest", "tie-second"];
        private static readonly string[] TheNewestTwoAndTheFindingsRow = ["w", "z", "findings-old"];
        private static readonly string[] TheNewEntryAndEveryOtherEntityAndType = ["team1-new", "team2-a", "team2-b", "team2-c", "portfolio1-a", "portfolio1-b", "portfolio1-c"];

        private readonly Dictionary<Database, Instance> instances = [];

        private SharedPostgresContainer? postgres;

        public enum Database
        {
            Sqlite,
            Postgres,
        }

        [OneTimeTearDown]
        public async Task StopDatabases()
        {
            foreach (var instance in instances.Values)
            {
                await instance.DisposeAsync();
            }

            if (postgres is not null)
            {
                await postgres.DisposeAsync();
            }
        }

        /// <summary>L1/F154: the rows of one type and entity id, newest first, equal times told apart by the higher id; the unordered read gives the same rows as a set.</summary>
        [Test]
        public async Task The_history_of_one_entity_lists_its_rows_newest_first_and_the_unordered_read_gives_the_same_rows([Values] Database database)
        {
            var instance = await Given(database, SeveralEntitiesAndTwoTypes());

            var history = instance.Names(store => store.HistoryOf(RefreshType.Team, 1));
            var unordered = instance.Names(store => store.AllOf(RefreshType.Team, 1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(history, Is.EqualTo(HistoryOfTeamOne), $"On {database}, the history of Team 1 was not exactly its own four rows newest first with the later-written of the two equal times ahead. The service keeps the newest rows by this order, so a wrong order keeps the wrong rows. Filter by type and entity id, order by ExecutedAt descending and then Id descending.");
                Assert.That(unordered, Is.EquivalentTo(history), $"On {database}, the unordered read of Team 1 gave other rows than its history. Both reads must give exactly the rows of that type and entity id.");
            }
        }

        /// <summary>L1/F155: an entity id and type nobody holds gives an empty list from both reads.</summary>
        [Test]
        public async Task A_type_and_entity_nobody_holds_has_an_empty_history_and_an_empty_unordered_read([Values] Database database)
        {
            var instance = await Given(database, SeveralEntitiesAndTwoTypes());

            var history = instance.Names(store => store.HistoryOf(RefreshType.Forecast, 99));
            var unordered = instance.Names(store => store.AllOf(RefreshType.Forecast, 99));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(history, Is.EqualTo(NoRows), $"On {database}, the history of an entity nobody holds was not empty. A refresh of a new entity would then prune rows of another one. Return an empty list when no row matches.");
                Assert.That(unordered, Is.EqualTo(NoRows), $"On {database}, the unordered read of an entity nobody holds was not empty. Return an empty list when no row matches.");
            }
        }

        /// <summary>L2/F158: each read sends the type and entity-id condition, the history also its order, instead of reading the whole table.</summary>
        [Test]
        public async Task Each_read_of_one_entity_sends_its_type_and_entity_condition_and_the_history_its_order_to_the_database([Values] Database database)
        {
            var instance = await Given(database, SeveralEntitiesAndTwoTypes());

            instance.Names(store => store.HistoryOf(RefreshType.Team, 1));
            var sentForTheHistory = instance.TakeStatementsSent();
            instance.Names(store => store.AllOf(RefreshType.Team, 1));
            var sentForTheUnorderedRead = instance.TakeStatementsSent();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sentForTheHistory, Has.Count.EqualTo(1), $"On {database}, the history was not read with one statement: {string.Join(" || ", sentForTheHistory)}");
                Assert.That(sentForTheHistory, Has.All.Matches<string>(statement => Regex.IsMatch(statement ?? string.Empty, "WHERE(?=[\\s\\S]*\"EntityId\"\\s*=)(?=[\\s\\S]*\"Type\"\\s*=)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))), $"On {database}, the history statement carried no WHERE on EntityId and Type, so the whole table was read and filtered in memory. Every read that filters must send its condition to the database. Statements sent: {string.Join(" || ", sentForTheHistory)}");
                Assert.That(sentForTheHistory, Has.All.Matches<string>(statement => Regex.IsMatch(statement ?? string.Empty, "ORDER BY\\s+\\S*\"ExecutedAt\"\\s+DESC\\s*,\\s*\\S*\"Id\"\\s+DESC", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))), $"On {database}, the history statement carried no ORDER BY ExecutedAt DESC, Id DESC, so the order was left to memory or to chance. Statements sent: {string.Join(" || ", sentForTheHistory)}");
                Assert.That(sentForTheUnorderedRead, Has.Count.EqualTo(1), $"On {database}, the unordered read was not made with one statement: {string.Join(" || ", sentForTheUnorderedRead)}");
                Assert.That(sentForTheUnorderedRead, Has.All.Matches<string>(statement => Regex.IsMatch(statement ?? string.Empty, "WHERE(?=[\\s\\S]*\"EntityId\"\\s*=)(?=[\\s\\S]*\"Type\"\\s*=)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1))), $"On {database}, the unordered read carried no WHERE on EntityId and Type, so the whole table was read. Statements sent: {string.Join(" || ", sentForTheUnorderedRead)}");
            }
        }

        /// <summary>L3/F161: the whole-table read gives the rows of several entities and types, as a set.</summary>
        [Test]
        public async Task Reading_everything_gives_the_rows_of_every_entity_and_type([Values] Database database)
        {
            var instance = await Given(database, SeveralEntitiesAndTwoTypes());

            var everything = instance.Names(store => store.GetAll());

            Assert.That(
                everything,
                Is.EquivalentTo(EveryStoredRow),
                $"On {database}, reading everything did not give exactly the six stored rows of two types and two entities. The listing of refresh logs and the orphan removal read the whole table. Return every row.");
        }

        /// <summary>L4/F164: one save writes the pending change of another table of the same unit of work.</summary>
        [Test]
        public async Task One_save_also_saves_the_pending_change_of_another_table_in_the_same_unit_of_work([Values] Database database)
        {
            var instance = await Given(database, SeveralEntitiesAndTwoTypes());

            instance.SaveWithAnotherTablePending();

            Assert.That(
                instance.OptionalFeatureKeysAsRead(),
                Is.EqualTo(TheOnlyPendingFeature),
                $"On {database}, the pending change of another table was not saved by the store's save. The old repository saved the whole unit of work, so a caller that changed two tables relied on one save writing both. Make Save save the scoped context, not only the refresh log.");
        }

        /// <summary>L5/F167: an added entry with findings is read back equal in a second scope.</summary>
        [Test]
        public async Task An_added_entry_with_findings_is_read_back_equal_by_the_next_reader_once_saved([Values] Database database)
        {
            var instance = await Given(database, []);

            instance.AddAndSave(AnEntryWithFindings());

            Assert.That(
                instance.EntriesAsRead(),
                Is.EqualTo(TheEntryWithFindingsAsDescribed),
                $"On {database}, a second reader did not see exactly the saved entry with every field and its findings. Saving must write the added row with everything the refresh log carries.");
        }

        /// <summary>L5/F168: a removed entry is gone once saved, and the rows beside it remain.</summary>
        [Test]
        public async Task A_removed_entry_is_gone_for_the_next_reader_once_saved_and_its_neighbours_remain([Values] Database database)
        {
            var instance = await Given(database, SeveralEntitiesAndTwoTypes());

            instance.RemoveAndSave(RefreshType.Team, 1, "team1-newest");

            Assert.That(
                instance.EntryNamesAsRead(),
                Is.EquivalentTo(RowsLeftAfterTheRemoval),
                $"On {database}, a second reader did not see exactly the five rows left after removing one entry and saving. Remove must mark exactly the given row for deletion and Save must write it.");
        }

        /// <summary>L6/F170: through the service, of two rows with equal ExecutedAt the higher Id is kept as the newer.</summary>
        [Test]
        public async Task Logging_a_refresh_keeps_the_later_written_of_two_rows_with_equal_times_as_the_newer([Values] Database database)
        {
            var instance = await Given(database, [Entry("oldest", RefreshType.Team, 1, Now.AddHours(-3)), Entry("tie-first", RefreshType.Team, 1, Now.AddHours(-1)), Entry("tie-second", RefreshType.Team, 1, Now.AddHours(-1))]);

            await instance.LogThroughTheService(Entry("newest", RefreshType.Team, 1, Now), retention: 2);

            Assert.That(
                instance.NamesNewestFirst(RefreshType.Team, 1),
                Is.EqualTo(TheNewEntryAndTheLaterOfTheTie),
                $"On {database}, logging a refresh with a retention of two did not keep the new entry and the later-written of the two rows with equal times. The service prunes by the store's history, so a wrong tie-break keeps the older of two equal rows.");
        }

        /// <summary>L6/F171: a findings row older than the window is kept while the other rows beyond it are removed.</summary>
        [Test]
        public async Task Logging_a_refresh_keeps_the_newest_row_with_findings_even_beyond_the_retention([Values] Database database)
        {
            var instance = await Given(database, [Entry("findings-old", RefreshType.Portfolio, 1, Now.AddHours(-10), AFinding()), Entry("x", RefreshType.Portfolio, 1, Now.AddHours(-5)), Entry("y", RefreshType.Portfolio, 1, Now.AddHours(-4)), Entry("z", RefreshType.Portfolio, 1, Now.AddHours(-3))]);

            await instance.LogThroughTheService(Entry("w", RefreshType.Portfolio, 1, Now), retention: 2);

            Assert.That(
                instance.NamesNewestFirst(RefreshType.Portfolio, 1),
                Is.EqualTo(TheNewestTwoAndTheFindingsRow),
                $"On {database}, logging a refresh with a retention of two did not leave the two newest rows plus the old row with findings. Refresh history shows the newest row that recorded findings, so that row must stay while the other rows beyond the window go.");
        }

        /// <summary>L6/F172: rows of another entity and of another type are untouched.</summary>
        [Test]
        public async Task Logging_a_refresh_prunes_only_that_entity_and_type([Values] Database database)
        {
            var instance = await Given(database, [
                Entry("team1-a", RefreshType.Team, 1, Now.AddHours(-3)),
                Entry("team1-b", RefreshType.Team, 1, Now.AddHours(-2)),
                Entry("team1-c", RefreshType.Team, 1, Now.AddHours(-1)),
                Entry("team2-a", RefreshType.Team, 2, Now.AddHours(-9)),
                Entry("team2-b", RefreshType.Team, 2, Now.AddHours(-8)),
                Entry("team2-c", RefreshType.Team, 2, Now.AddHours(-7)),
                Entry("portfolio1-a", RefreshType.Portfolio, 1, Now.AddHours(-9)),
                Entry("portfolio1-b", RefreshType.Portfolio, 1, Now.AddHours(-8)),
                Entry("portfolio1-c", RefreshType.Portfolio, 1, Now.AddHours(-7)),
            ]);

            await instance.LogThroughTheService(Entry("team1-new", RefreshType.Team, 1, Now), retention: 1);

            Assert.That(
                instance.EntryNamesAsRead(),
                Is.EquivalentTo(TheNewEntryAndEveryOtherEntityAndType),
                $"On {database}, logging a refresh for Team 1 with a retention of one did not leave exactly the new entry and every row of the other entity and the other type. Pruning must remove only the excess of the entity and type that was logged.");
        }

        private static string Describe(RefreshLog entry)
            => $"{entry.Type}|{entry.EntityId}|{entry.EntityName}|{entry.ItemCount}|{entry.Mode}|{entry.RecordsScanned}|{entry.RecordsFetched}|{entry.DurationMs}|{entry.ExecutedAt:yyyy-MM-ddTHH:mm:ss}|{entry.Success}|{entry.Cancelled}|{entry.Skipped}|{entry.RecordsWhoseLinksNamedMoreThanOneParent}|{entry.RecordsPlacedFromLinksNamingMoreThanOneParent}|{DescribeFindings(entry.Findings)}";

        private static string DescribeFindings(List<RefreshFinding>? findings)
            => findings is null ? "none" : string.Join(";", findings.Select(finding => $"{finding.Kind}/{finding.Setting}/{finding.Named}/{string.Join("+", finding.Seen)}/{finding.HadANextSource}"));

        private static RefreshLog Entry(string name, RefreshType type, int entityId, DateTime executedAt, RefreshFinding? finding = null) => new()
        {
            Type = type,
            EntityId = entityId,
            EntityName = name,
            ExecutedAt = executedAt,
            Success = true,
            Findings = finding is null ? null : [finding],
        };

        private static RefreshFinding AFinding() => new(RefreshFindingKind.ParentSourceMatchedNothing, RefreshFindingSetting.ParentOverrideField, "Epic Link", ["Parent Link"], true);

        private static RefreshLog AnEntryWithFindings() => new()
        {
            Type = RefreshType.Portfolio,
            EntityId = 7,
            EntityName = "Ocean Explorer",
            ItemCount = 12,
            Mode = SyncMode.Delta,
            RecordsScanned = 100,
            RecordsFetched = 40,
            DurationMs = 1500,
            ExecutedAt = Now,
            Success = true,
            Cancelled = false,
            Skipped = true,
            RecordsWhoseLinksNamedMoreThanOneParent = 2,
            RecordsPlacedFromLinksNamingMoreThanOneParent = 3,
            Findings = [new RefreshFinding(RefreshFindingKind.NamedLinkMatchedNothing, RefreshFindingSetting.DependencyField, "Blocks", ["Relates", "Duplicates"], true)],
        };

        // Written oldest first so that the two rows with equal times get ids in the order of their names,
        // and the newest row is neither the first nor the last one written.
        private static RefreshLog[] SeveralEntitiesAndTwoTypes() =>
        [
            Entry("team1-oldest", RefreshType.Team, 1, Now.AddHours(-3)),
            Entry("team1-tie-first", RefreshType.Team, 1, Now.AddHours(-1)),
            Entry("team1-newest", RefreshType.Team, 1, Now),
            Entry("team1-tie-second", RefreshType.Team, 1, Now.AddHours(-1)),
            Entry("team2-only", RefreshType.Team, 2, Now.AddHours(1)),
            Entry("portfolio1-only", RefreshType.Portfolio, 1, Now.AddHours(2)),
        ];

        private async Task<Instance> Given(Database database, RefreshLog[] stored)
        {
            if (!instances.TryGetValue(database, out var instance))
            {
                instance = await StartInstance(database);
                instances[database] = instance;
            }

            await instance.Reset(stored);

            return instance;
        }

        private async Task<Instance> StartInstance(Database database)
        {
            var statements = new StatementsSent();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-refresh-log-parity-{Guid.NewGuid():N}.db");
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
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.MigrateAsync();
            }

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
            public async Task Reset(RefreshLog[] stored)
            {
                using (var scope = provider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                    context.RefreshLogs.RemoveRange(context.RefreshLogs);
                    context.OptionalFeatures.RemoveRange(context.OptionalFeatures);
                    await context.SaveChangesAsync();

                    foreach (var entry in stored)
                    {
                        context.RefreshLogs.Add(entry);
                        await context.SaveChangesAsync();
                    }
                }

                statements.Clear();
            }

            public List<string> TakeStatementsSent()
            {
                var taken = statements.Texts.ToList();
                statements.Clear();

                return taken;
            }

            public IReadOnlyList<string> Names(Func<Store, IEnumerable<RefreshLog>> read)
            {
                using var scope = provider.CreateScope();

                return [.. read(new Store(PortOf(scope))).Select(entry => entry.EntityName)];
            }

            public void SaveWithAnotherTablePending()
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                context.OptionalFeatures.Add(new OptionalFeature { Id = 0, Key = "pending-flag", Name = "Pending flag", Description = "Saved with the refresh log", Enabled = true });

                store.Save();
            }

            public void AddAndSave(RefreshLog entry)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Add(entry);
                store.Save();
            }

            public void RemoveAndSave(RefreshType type, int entityId, string name)
            {
                using var scope = provider.CreateScope();
                var store = new Store(PortOf(scope));

                store.Remove(store.AllOf(type, entityId).Single(entry => entry.EntityName == name));
                store.Save();
            }

            public async Task LogThroughTheService(RefreshLog entry, int retention)
            {
                using var scope = provider.CreateScope();
                var contract = ContractOfTheStore();

                Assert.That(
                    typeof(RefreshLogService).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType),
                    Has.Member(contract),
                    $"The refresh log service does not take {StoreContract}. It must read and write the refresh log through the named store and no longer through the generic repository, so its pruning follows the store's history order.");

                var appSettings = new Mock<IAppSettingService>();
                appSettings.Setup(settings => settings.GetRefreshLogRetentionRuns()).Returns(retention);

                var unitReader = new Mock<IUnitReader>();
                unitReader.Setup(reader => reader.AllUnitNamesAndCutoffs()).Returns([]);

                var service = ActivatorUtilities.CreateInstance<RefreshLogService>(
                    scope.ServiceProvider,
                    PortOf(scope),
                    appSettings.Object,
                    unitReader.Object,
                    NullLogger<RefreshLogService>.Instance);

                await ((IRefreshLogService)service).LogRefreshAsync(entry);
            }

            public IReadOnlyList<string> NamesNewestFirst(RefreshType type, int entityId)
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.RefreshLogs.AsNoTracking().ToList()
                    .Where(entry => entry.Type == type && entry.EntityId == entityId)
                    .OrderByDescending(entry => entry.ExecutedAt)
                    .ThenByDescending(entry => entry.Id)
                    .Select(entry => entry.EntityName)];
            }

            public IReadOnlyList<string> EntryNamesAsRead()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.RefreshLogs.AsNoTracking().ToList().Select(entry => entry.EntityName)];
            }

            public IReadOnlyList<string> EntriesAsRead()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.RefreshLogs.AsNoTracking().ToList().Select(RefreshLogStoreParityOnBothProvidersTests.Describe)];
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

            private static Type ContractOfTheStore()
            {
                var contract = typeof(Team).Assembly.GetType(StoreContract);

                Assert.That(contract, Is.Not.Null, $"The port {StoreContract} does not exist yet. The refresh log must be read and written through a named store; create the contract with the members the service uses: Add, Remove, Save, GetAll, HistoryOf and AllOf.");

                return contract!;
            }

            private static object PortOf(IServiceScope scope)
            {
                var contract = ContractOfTheStore();
                var adapter = typeof(Team).Assembly.GetType(StoreAdapter);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(adapter, Is.Not.Null, $"The adapter {StoreAdapter} does not exist yet. Create the plain adapter over the database context that implements the port.");
                    Assert.That(contract.IsAssignableFrom(adapter), Is.True, $"{StoreAdapter} does not implement {StoreContract}.");
                }

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }
        }

        private sealed class Store(object port)
        {
            public IEnumerable<RefreshLog> GetAll() => (IEnumerable<RefreshLog>)Call(port, "GetAll")!;

            public IEnumerable<RefreshLog> HistoryOf(RefreshType type, int entityId) => (IEnumerable<RefreshLog>)Call(port, "HistoryOf", type, entityId)!;

            public IEnumerable<RefreshLog> AllOf(RefreshType type, int entityId) => (IEnumerable<RefreshLog>)Call(port, "AllOf", type, entityId)!;

            public void Add(RefreshLog entry) => AwaitIfTask(Call(port, "Add", entry));

            public void Remove(RefreshLog entry) => AwaitIfTask(Call(port, "Remove", entry));

            public void Save() => AwaitIfTask(Call(port, "Save"));

            private static object? Call(object target, string member, params object[] arguments)
            {
                var method = target.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

                Assert.That(method, Is.Not.Null, $"The port {target.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the service uses.");

                return method!.Invoke(target, arguments);
            }

            private static void AwaitIfTask(object? result)
            {
                if (result is Task task)
                {
                    task.GetAwaiter().GetResult();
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
