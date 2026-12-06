using System.Data.Common;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// Looking up one row by a condition asks the database for that row only, and answers the same on SQLite and on
    /// Postgres: the row, nothing when no row matches, whether any row matches, and a refusal when two rows match.
    /// The lookup is observed through the statements the database receives and the rows the context keeps track of.
    /// </summary>
    [TestFixture]
    public class RepositoryConditionLookupOnBothProvidersTests : IntegrationFixture
    {
        private static readonly int[] OwnerTwoOnly = [2];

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
        public async Task A_snapshot_looked_up_by_a_condition_is_the_only_snapshot_read_and_tracked([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var found = instance.Snapshots.OneMatching(snapshot => snapshot.OwnerId == 2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found?.OwnerId, Is.EqualTo(2), $"On {database}, the lookup for owner 2 did not return the snapshot of owner 2. Callers would act on another row. Return the single row that matches the condition.");
                Assert.That(instance.StatementsSent, Has.Count.EqualTo(1).And.All.Matches<string>(HasAWhere), $"On {database}, the lookup did not send exactly one statement with a WHERE, so the whole table was read. Send the condition to the database. Statements sent: {instance.Sent}");
                Assert.That(instance.Tracked<BlockedCountSnapshot>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<BlockedCountSnapshot>()} of 6 snapshots are tracked after looking up one. Every tracked row is held in memory and checked at save. Read and track only the matching row.");
            }
        }

        [Test]
        public async Task A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var found = instance.Features.FeatureWithReferenceId("SEARCH-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found?.ReferenceId, Is.EqualTo("SEARCH-1"), $"On {database}, the lookup for SEARCH-1 did not return that Feature. Return the single Feature that matches the condition.");
                Assert.That(instance.StatementsSent, Is.Not.Empty.And.All.Matches<string>(FiltersByReferenceId), $"On {database}, a statement does not filter the Features by their reference, so every Feature was read. Filter the Features in the query and keep their includes. Statements sent: {instance.Sent}");
                Assert.That(instance.Tracked<Feature>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<Feature>()} of 3 Features are tracked after looking up one. Track only the matching Feature.");
                Assert.That(instance.Tracked<Portfolio>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<Portfolio>()} Portfolios are tracked, but SEARCH-1 belongs to 1. The Portfolios of the other Features were read too. Read only the graph of the matching Feature.");
                Assert.That(instance.Tracked<FeatureWork>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<FeatureWork>()} FeatureWork rows are tracked, but SEARCH-1 has 1. The work of the other Features was read too. Read only the graph of the matching Feature.");
                Assert.That(instance.Tracked<Team>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<Team>()} Teams are tracked, but SEARCH-1 involves 1. The Teams of the other Features were read too. Read only the graph of the matching Feature.");
                Assert.That(instance.Tracked<WhenForecast>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<WhenForecast>()} completion forecasts are tracked, but SEARCH-1 has 1. The forecasts of the other Features were read too. Read only the graph of the matching Feature.");
            }
        }

        [Test]
        public async Task Asking_whether_a_blocked_transition_exists_reads_and_tracks_only_the_match([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var workItem = instance.WorkItems.WithOneTransition;

            var exists = instance.Transitions.AnyMatching(transition => transition.WorkItemId == workItem);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(exists, Is.True, $"On {database}, a blocked transition of a work item with one blocked period exists but the answer was false. Answer true when a row matches.");
                Assert.That(instance.StatementsSent, Has.Count.EqualTo(1).And.All.Matches<string>(HasAWhere), $"On {database}, the question did not send exactly one statement with a WHERE, so the whole table was read. Send the condition to the database. Statements sent: {instance.Sent}");
                Assert.That(instance.Tracked<WorkItemBlockedTransition>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<WorkItemBlockedTransition>()} of 6 blocked transitions are tracked after asking about one. Read and track only the matching row.");
            }
        }

        [Test]
        public async Task A_blocked_transition_is_reported_missing_when_no_row_matches([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var workItem = instance.WorkItems.WithNone;

            var exists = instance.Transitions.AnyMatching(transition => transition.WorkItemId == workItem);

            Assert.That(exists, Is.False, $"On {database}, no blocked transition exists for a work item that was never blocked but the answer was true. Answer false when no row matches.");
        }

        [Test]
        public async Task A_snapshot_looked_up_by_a_condition_nobody_meets_gives_nothing([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var found = instance.Snapshots.OneMatching(snapshot => snapshot.OwnerId == 99);

            Assert.That(found, Is.Null, $"On {database}, a lookup for owner 99, which no snapshot has, returned a row. A caller would treat it as the snapshot. Return null when no row matches.");
        }

        [Test]
        public async Task A_condition_that_two_snapshots_meet_is_refused([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var lookup = () => instance.Snapshots.OneMatching(snapshot => snapshot.OwnerId == 3);

            Assert.That(lookup, Throws.TypeOf<InvalidOperationException>(), $"On {database}, a condition met by the Team snapshot and the Portfolio snapshot of owner 3 did not throw InvalidOperationException. A lookup of one row must refuse when two match instead of picking one.");
        }

        [Test]
        public async Task Asking_about_a_condition_that_two_blocked_transitions_meet_is_refused([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var workItem = instance.WorkItems.WithTwoTransitions;

            var question = () => instance.Transitions.AnyMatching(transition => transition.WorkItemId == workItem);

            Assert.That(question, Throws.TypeOf<InvalidOperationException>(), $"On {database}, a condition met by two blocked transitions of one work item did not throw InvalidOperationException. The question must refuse when two rows match instead of answering true.");
        }

        [Test]
        public async Task A_condition_the_database_cannot_translate_is_refused_instead_of_read_from_the_whole_table([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var lookup = () => instance.Snapshots.OneMatching(snapshot => OwnerRuleHolds(snapshot.OwnerId));

            Assert.That(lookup, Throws.TypeOf<InvalidOperationException>(), $"On {database}, a condition that calls a method the database cannot run did not throw InvalidOperationException. It was answered by reading the whole table and filtering in memory. Send the condition to the database so an untranslatable one is refused.");
        }

        [Test]
        public async Task A_lookup_answers_from_the_stored_value_after_an_unsaved_edit_of_the_condition_column([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);
            var workItem = instance.WorkItems.WithOneTransition;
            var open = instance.Transitions.OneMatching(transition => transition.WorkItemId == workItem && transition.LeftAt == null)!;
            open.LeftAt = new DateTime(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc);

            var again = instance.Transitions.OneMatching(transition => transition.WorkItemId == workItem && transition.LeftAt == null);

            Assert.That(again?.Id, Is.EqualTo(open.Id), $"On {database}, after an edit that was not saved, the lookup for the open transition did not return it. The database still holds it as open, so the lookup must answer from what is stored, not from the unsaved edit. Filter in the database.");
        }

        private static bool OwnerRuleHolds(int owner) => owner == 2;

        [Test]
        public async Task Snapshots_read_as_a_query_still_send_their_condition_to_the_database([Values] Database database)
        {
            await using var instance = await GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(database);

            var found = instance.Snapshots.AllMatching(snapshot => snapshot.OwnerId == 2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.Select(snapshot => snapshot.OwnerId), Is.EqualTo(OwnerTwoOnly), $"On {database}, the query for owner 2 did not return exactly the snapshot of owner 2.");
                Assert.That(instance.StatementsSent, Is.Not.Empty.And.All.Matches<string>(HasAWhere), $"On {database}, the recording saw no WHERE for a condition given as an expression, so the checks above could not tell a whole-table read from a broken recording. Statements sent: {instance.Sent}");
                Assert.That(instance.Tracked<BlockedCountSnapshot>(), Is.EqualTo(1), $"On {database}, {instance.Tracked<BlockedCountSnapshot>()} snapshots are tracked after a filtered query for one.");
            }
        }

        private static bool FiltersByReferenceId(string? statement)
            => Regex.IsMatch(statement ?? string.Empty, @"\bWHERE\b[^\r\n]*\bReferenceId\b", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        private static bool HasAWhere(string? statement)
            => Regex.IsMatch(statement ?? string.Empty, @"\bWHERE\b", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        private async Task<Instance> GivenSixBlockedCountSnapshotsFiveTransitionsAndThreeFeatures(Database database)
        {
            var statements = new StatementsSent();
            WorkItemsWithBlockedTransitions workItems;
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-condition-lookup-{Guid.NewGuid():N}.db");
            ServiceProvider provider;

            if (database == Database.Sqlite)
            {
                provider = BuildProvider(statements, options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", sqlite => sqlite.MigrationsAssembly("Lighthouse.Migrations.Sqlite")));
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
                SeedSnapshots(context);
                var workItemIds = await SeedBlockedTransitions(context);
                SeedFeatures(context);
                await context.SaveChangesAsync();
                workItems = workItemIds;
            }

            statements.Clear();

            return new Instance(provider, statements, databaseFile, workItems);
        }

        private static void SeedSnapshots(LighthouseAppContext context)
        {
            var day = new DateOnly(2026, 11, 30);

            for (var owner = 1; owner <= 5; owner++)
            {
                context.BlockedCountSnapshots.Add(new BlockedCountSnapshot { OwnerId = owner, OwnerType = OwnerType.Team, RecordedAt = day, BlockedCount = owner });
            }

            context.BlockedCountSnapshots.Add(new BlockedCountSnapshot { OwnerId = 3, OwnerType = OwnerType.Portfolio, RecordedAt = day, BlockedCount = 7 });
        }

        private static async Task<WorkItemsWithBlockedTransitions> SeedBlockedTransitions(LighthouseAppContext context)
        {
            var enteredAt = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);
            var dispatch = new Team { Name = "Dispatch", WorkTrackingSystemConnection = AConnection("Dispatch") };
            var workItems = Enumerable.Range(1, 5)
                .Select(number => new WorkItem { ReferenceId = $"DISPATCH-{number}", Name = $"Dispatch item {number}", Order = number.ToString(), Team = dispatch })
                .ToList();

            context.WorkItems.AddRange(workItems);
            await context.SaveChangesAsync();

            foreach (var workItem in workItems)
            {
                context.WorkItemBlockedTransitions.Add(new WorkItemBlockedTransition { WorkItemId = workItem.Id, EnteredAt = enteredAt, LeftAt = null });
            }

            var fifth = workItems[4];
            context.WorkItemBlockedTransitions.Add(new WorkItemBlockedTransition { WorkItemId = fifth.Id, EnteredAt = enteredAt.AddDays(-5), LeftAt = enteredAt.AddDays(-3) });

            return new WorkItemsWithBlockedTransitions(workItems[2].Id, fifth.Id, workItems.Max(workItem => workItem.Id) + 1000);
        }

        private static void SeedFeatures(LighthouseAppContext context)
        {
            var atlas = new Team { Name = "Atlas", WorkTrackingSystemConnection = AConnection("Atlas") };
            var borealis = new Team { Name = "Borealis", WorkTrackingSystemConnection = AConnection("Borealis") };
            var platform = new Portfolio { Name = "Platform", WorkTrackingSystemConnection = AConnection("Platform") };
            var payments = new Portfolio { Name = "Payments", WorkTrackingSystemConnection = AConnection("Payments") };

            var checkout = new Feature { Name = "Checkout", ReferenceId = "CHECKOUT-1", Order = "1" };
            checkout.FeatureWork.Add(new FeatureWork(atlas, 3, 3, checkout));
            checkout.FeatureWork.Add(new FeatureWork(borealis, 2, 2, checkout));
            checkout.Portfolios.AddRange([platform, payments]);

            var search = new Feature(atlas, 2) { Name = "Search", ReferenceId = "SEARCH-1", Order = "2" };
            search.Portfolios.Add(platform);

            var paymentProvider = new Feature(borealis, 2) { Name = "Payment provider", ReferenceId = "PAYMENTS-1", Order = "3" };
            paymentProvider.Portfolios.Add(payments);

            context.Features.AddRange(checkout, search, paymentProvider);

            // The forecast rows name their Feature by id, so they are added once each Feature has one.
            context.SaveChanges();
            AddForecasts(context, checkout, atlas, borealis);
            AddForecasts(context, search, atlas);
            AddForecasts(context, paymentProvider, borealis);
        }

        private static void AddForecasts(LighthouseAppContext context, Feature feature, params Team[] teams)
        {
            var createdAt = new DateTime(2026, 10, 24, 9, 0, 0, DateTimeKind.Utc);

            foreach (var team in teams)
            {
                var completion = new WhenForecast { FeatureId = feature.Id, TeamId = team.Id, TotalTrials = 100, CreationTime = createdAt };
                completion.SimulationResults.Add(new IndividualSimulationResult { Key = 10 + team.Name.Length, Value = 60 });
                context.Set<WhenForecast>().Add(completion);
            }
        }

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };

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

        private sealed record WorkItemsWithBlockedTransitions(int WithOneTransition, int WithTwoTransitions, int WithNone);

        private sealed class Instance : IAsyncDisposable
        {
            private readonly ServiceProvider provider;
            private readonly IServiceScope scope;
            private readonly StatementsSent statements;
            private readonly LighthouseAppContext context;
            private readonly string databaseFile;

            public Instance(ServiceProvider provider, StatementsSent statements, string databaseFile, WorkItemsWithBlockedTransitions workItems)
            {
                WorkItems = workItems;
                this.provider = provider;
                this.statements = statements;
                this.databaseFile = databaseFile;
                scope = provider.CreateScope();
                context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                Snapshots = new ConditionReadingRepository<BlockedCountSnapshot>(context, database => database.Set<BlockedCountSnapshot>());
                Transitions = new ConditionReadingRepository<WorkItemBlockedTransition>(context, database => database.Set<WorkItemBlockedTransition>());
                Features = new FeatureRepository(context, FeatureOrderingTestHelper.FollowingTheTracker(), NullLogger<FeatureRepository>.Instance);
            }

            public WorkItemsWithBlockedTransitions WorkItems { get; }

            public ConditionReadingRepository<BlockedCountSnapshot> Snapshots { get; }

            public ConditionReadingRepository<WorkItemBlockedTransition> Transitions { get; }

            public FeatureRepository Features { get; }

            public IReadOnlyList<string> StatementsSent => statements.Texts;

            public string Sent => string.Join(" || ", statements.Texts);

            public int Tracked<T>() where T : class => context.ChangeTracker.Entries<T>().Count();

            public async ValueTask DisposeAsync()
            {
                scope.Dispose();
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

            public List<string> Texts => texts;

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
