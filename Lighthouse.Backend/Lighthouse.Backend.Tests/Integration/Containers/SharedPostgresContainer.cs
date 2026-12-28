using Npgsql;
using Testcontainers.PostgreSql;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The one Postgres server of the test run. It starts when a test first asks for a database, so a run without such
    /// a test needs no Docker, and <see cref="SharedPostgresContainerLifetime"/> stops it. Starting a server takes
    /// seconds; a new database on a running one takes milliseconds, and keeps every test's rows out of every other
    /// test's way just the same.
    /// </summary>
    public static class SharedPostgresContainer
    {
        private static readonly Lazy<Task<PostgreSqlContainer>> Server = new(StartTheServerAsync);

        /// <summary>Creates a database nobody else uses, without any table, and returns its connection string.</summary>
        public static async Task<string> NewEmptyDatabaseAsync()
        {
            var server = await Server.Value;
            var databaseName = $"t_{Guid.NewGuid():N}";

            await using var connection = new NpgsqlConnection(ConnectionStringTo(server));
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();

            return ConnectionStringTo(server, databaseName);
        }

        internal static async Task StopIfStartedAsync()
        {
            if (Server is { IsValueCreated: true, Value.IsCompletedSuccessfully: true })
            {
                await (await Server.Value).DisposeAsync();
            }
        }

        // Hundreds of tests each bring a database, and every database gets a connection pool of its own. The server
        // therefore allows more connections than its default of 100, and an idle connection is closed after seconds.
        private static string ConnectionStringTo(PostgreSqlContainer server, string? databaseName = null)
        {
            var connectionString = new NpgsqlConnectionStringBuilder(server.GetConnectionString())
            {
                ConnectionIdleLifetime = 2,
                ConnectionPruningInterval = 1,
            };

            if (databaseName is not null)
            {
                connectionString.Database = databaseName;
            }

            return connectionString.ConnectionString;
        }

        private static async Task<PostgreSqlContainer> StartTheServerAsync()
        {
            try
            {
                var server = new PostgreSqlBuilder("postgres:19-trixie")
                    .WithCommand("-c", "max_connections=500")
                    .Build();

                await server.StartAsync();
                return server;
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "The shared Postgres server of the test run did not start, so no test can get a database from it. Every " +
                    "test that asks for one fails like this; the cause is not in the test. Check that Docker runs and can be " +
                    $"reached ('docker info'), then run the tests again. The start failed with: {exception.Message}",
                    exception);
            }
        }
    }
}
