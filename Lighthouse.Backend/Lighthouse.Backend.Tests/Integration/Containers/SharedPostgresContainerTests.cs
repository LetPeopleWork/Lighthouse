using Lighthouse.Backend.Data;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    [TestFixture]
    public class SharedPostgresContainerTests : IntegrationFixture
    {
        [Test]
        public async Task Two_requests_get_two_databases_and_what_one_writes_the_other_does_not_hold()
        {
            var first = await SharedPostgresContainer.NewEmptyDatabaseAsync();
            var second = await SharedPostgresContainer.NewEmptyDatabaseAsync();

            await AnswerOf(first, "CREATE TABLE written_by_the_first (id integer); INSERT INTO written_by_the_first VALUES (1)");

            const string howManyTables = "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'";
            using (Assert.EnterMultipleScope())
            {
                Assert.That(DatabaseIn(second), Is.Not.EqualTo(DatabaseIn(first)));
                Assert.That(ServerIn(second), Is.EqualTo(ServerIn(first)));
                Assert.That(await AnswerOf(first, howManyTables), Is.EqualTo(1));
                Assert.That(await AnswerOf(second, howManyTables), Is.Zero, "The second database holds a table before its test has made one.");
            }
        }

        [Test]
        public async Task Requests_at_the_same_moment_and_later_ones_are_all_served_by_one_server()
        {
            var atTheSameMoment = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(SharedPostgresContainer.NewEmptyDatabaseAsync)));
            var later = await SharedPostgresContainer.NewEmptyDatabaseAsync();

            var servers = atTheSameMoment.Append(later).Select(ServerIn).Distinct();

            Assert.That(servers, Has.Exactly(1).Items, "Each request for a database may only reach the one server of the run.");
        }

        [Test]
        public async Task More_connections_than_the_default_limit_of_100_are_open_together_over_many_databases()
        {
            const int databases = 15;
            const int connectionsForEach = 10;
            var open = new List<NpgsqlConnection>();

            try
            {
                for (var database = 0; database < databases; database++)
                {
                    var connectionString = await SharedPostgresContainer.NewEmptyDatabaseAsync();
                    for (var number = 0; number < connectionsForEach; number++)
                    {
                        var connection = new NpgsqlConnection(connectionString);
                        open.Add(connection);
                        await connection.OpenAsync();
                    }
                }

                var backends = new HashSet<object?>();
                foreach (var connection in open)
                {
                    backends.Add(await AnswerOf(connection, "SELECT pg_backend_pid()"));
                }

                Assert.That(backends, Has.Count.EqualTo(databases * connectionsForEach), "Every connection is answered by a backend of its own while all are open.");
            }
            finally
            {
                foreach (var connection in open)
                {
                    await connection.DisposeAsync();
                }
            }
        }

        [Test]
        public async Task A_migrated_copy_is_what_all_migrations_make_on_an_empty_database()
        {
            var copy = await SharedPostgresContainer.NewMigratedDatabaseAsync();

            await using var context = ContextOn(copy);
            var known = context.Database.GetMigrations().ToList();
            var applied = await context.Database.GetAppliedMigrationsAsync();
            var pending = await context.Database.GetPendingMigrationsAsync();
            var defaultOfSkipped = await AnswerOf(copy, "SELECT column_default FROM information_schema.columns WHERE table_name = 'RefreshLogs' AND column_name = 'Skipped'");
            var firstUnitNumber = await AnswerOf(copy, "SELECT \"Next\"::text FROM \"UnitCounter\"");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(known, Is.Not.Empty, "The Postgres migrations were not found, so there is nothing to compare the copy with.");
                Assert.That(applied, Is.EqualTo(known));
                Assert.That(pending, Is.Empty);
                Assert.That(defaultOfSkipped, Is.EqualTo("false"), "Only a migration gives this column a default. Without it the database was built from the model.");
                Assert.That(firstUnitNumber, Is.EqualTo("1"), "A migration writes this row; an installation without it cannot number its first unit.");
            }
        }

        [Test]
        public async Task What_one_migrated_copy_holds_another_does_not()
        {
            var first = await SharedPostgresContainer.NewMigratedDatabaseAsync();
            var second = await SharedPostgresContainer.NewMigratedDatabaseAsync();

            await AnswerOf(first, "INSERT INTO \"AppSettings\" (\"Key\", \"Id\", \"Value\") VALUES ('written by the first', 1, '1')");

            const string howManyOfTheFirst = "SELECT count(*) FROM \"AppSettings\" WHERE \"Key\" = 'written by the first'";
            using (Assert.EnterMultipleScope())
            {
                Assert.That(DatabaseIn(second), Is.Not.EqualTo(DatabaseIn(first)));
                Assert.That(await AnswerOf(first, howManyOfTheFirst), Is.EqualTo(1));
                Assert.That(await AnswerOf(second, howManyOfTheFirst), Is.Zero, "What one test writes reached the database of another.");
            }
        }

        [Test]
        public async Task The_server_turns_away_a_connection_to_the_template_and_goes_on_copying_it()
        {
            var copy = new NpgsqlConnectionStringBuilder(await SharedPostgresContainer.NewMigratedDatabaseAsync());
            var template = new NpgsqlConnectionStringBuilder(copy.ConnectionString) { Database = SharedPostgresContainer.TemplateName }.ConnectionString;

            var refusal = await Assert.ThrowsAsync<PostgresException>(() => AnswerOf(template, "SELECT 1"));
            var later = await SharedPostgresContainer.NewMigratedDatabaseAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal!.SqlState, Is.EqualTo(PostgresErrorCodes.ObjectNotInPrerequisiteState), $"The template exists but accepts no connection; a wrong name is refused for another reason. The server said: {refusal.MessageText}");
                Assert.That(await AnswerOf(later, "SELECT count(*) FROM \"UnitCounter\""), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task Migrated_copies_asked_for_at_the_same_moment_and_later_are_all_complete()
        {
            var atTheSameMoment = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(SharedPostgresContainer.NewMigratedDatabaseAsync)));
            var copies = atTheSameMoment.Append(await SharedPostgresContainer.NewMigratedDatabaseAsync()).ToList();

            var pending = new List<string>();
            foreach (var copy in copies)
            {
                await using var context = ContextOn(copy);
                pending.AddRange(await context.Database.GetPendingMigrationsAsync());
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(copies.Select(DatabaseIn), Is.Unique);
                Assert.That(pending, Is.Empty);
            }
        }

        private static LighthouseAppContext ContextOn(string connectionString)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres"))
                .Options;
            return new LighthouseAppContext(options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);
        }

        private static string? DatabaseIn(string connectionString) => new NpgsqlConnectionStringBuilder(connectionString).Database;

        private static string ServerIn(string connectionString)
        {
            var parts = new NpgsqlConnectionStringBuilder(connectionString);
            return $"{parts.Host}:{parts.Port}";
        }

        private static async Task<object?> AnswerOf(string connectionString, string sql)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            return await AnswerOf(connection, sql);
        }

        private static async Task<object?> AnswerOf(NpgsqlConnection connection, string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            return await command.ExecuteScalarAsync();
        }
    }
}
