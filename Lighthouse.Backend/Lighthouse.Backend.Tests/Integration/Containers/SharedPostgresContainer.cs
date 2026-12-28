using Lighthouse.Backend.Data;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// The one Postgres server of the test run. It starts when a test first asks for a database, so a run without such
    /// a test needs no Docker, and <see cref="SharedPostgresContainerLifetime"/> stops it. Starting a server takes
    /// seconds; a new database on a running one takes milliseconds, and keeps every test's rows out of every other
    /// test's way just the same. Running all migrations takes seconds too, so they run once, in a template that each
    /// migrated database is copied from.
    /// </summary>
    public static class SharedPostgresContainer
    {
        internal const string TemplateName = "template_lighthouse";

        private static readonly Lazy<Task<PostgreSqlContainer>> Server = new(StartTheServerAsync);

        private static readonly Lazy<Task> Template = new(BuildTheTemplateAsync);

        /// <summary>
        /// Creates a database nobody else uses, as the migrations leave a new installation, and returns its connection string.
        /// </summary>
        public static async Task<string> NewMigratedDatabaseAsync()
        {
            var connectionString = ConnectionStringTo(await Server.Value, NewDatabaseName());
            await CopyTheMigratedDatabaseToAsync(connectionString);
            return connectionString;
        }

        /// <summary>
        /// Creates the database a connection string names, migrated. For a host that keeps one connection string while each
        /// of its tests starts over: the test deletes the database first.
        /// </summary>
        public static async Task CopyTheMigratedDatabaseToAsync(string connectionString)
        {
            await Template.Value;
            var databaseName = new NpgsqlConnectionStringBuilder(connectionString).Database;
            await RunOnTheServerAsync($"CREATE DATABASE \"{databaseName}\" TEMPLATE {TemplateName}");
        }

        /// <summary>
        /// Creates a database nobody else uses, without any table, and returns its connection string. For a test that runs
        /// the migrations itself or needs no table.
        /// </summary>
        public static async Task<string> NewEmptyDatabaseAsync()
        {
            var databaseName = NewDatabaseName();
            await RunOnTheServerAsync($"CREATE DATABASE \"{databaseName}\"");
            return ConnectionStringTo(await Server.Value, databaseName);
        }

        internal static async Task StopIfStartedAsync()
        {
            if (Server is { IsValueCreated: true, Value.IsCompletedSuccessfully: true })
            {
                await (await Server.Value).DisposeAsync();
            }
        }

        private static string NewDatabaseName() => $"t_{Guid.NewGuid():N}";

        private static async Task RunOnTheServerAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(ConnectionStringTo(await Server.Value));
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }

        // Postgres copies a database only while nobody is connected to it. Once the template is built the server itself
        // turns every connection to it away, so no test can hold up a copy or change what the others are copied from.
        private static async Task BuildTheTemplateAsync()
        {
            var server = await Server.Value;
            try
            {
                await RunOnTheServerAsync($"CREATE DATABASE {TemplateName}");
                await MigrateAsync(new NpgsqlConnectionStringBuilder(ConnectionStringTo(server, TemplateName)) { Pooling = false }.ConnectionString);
                await RunOnTheServerAsync($"ALTER DATABASE {TemplateName} ALLOW_CONNECTIONS false");
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "The migrated Postgres database that the tests copy could not be built, so no test can get a copy of it. Every " +
                    "test that asks for one fails like this; the cause is not in the test. Look for a Postgres migration that fails " +
                    "on a new, empty database, correct it, build the solution and run the tests again. The build failed with: " +
                    exception.Message,
                    exception);
            }
        }

        private static async Task MigrateAsync(string connectionString)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres"))
                .Options;
            await using var context = new LighthouseAppContext(options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);
            await context.Database.MigrateAsync();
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
