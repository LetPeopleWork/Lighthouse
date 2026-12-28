using Lighthouse.Backend.Tests.TestHelpers;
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
