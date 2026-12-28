// Goes into the test project of a throwaway worktree only; see test-databases-show.sh.
// Asks for databases the way the tests do and writes what it finds to the file EXAMINE_SAYS names. It judges nothing.
#pragma warning disable

using System.Data.Common;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Tests.Integration.Containers;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    [TestFixture]
    [NonParallelizable]
    public class ExaminerLooksAtDatabases
    {
        private const int AskedForTogether = 8;

        private static string directory = null!;

        [SetUp]
        public void MakeADirectory() => directory = Directory.CreateTempSubdirectory("lighthouse-examine-").FullName;

        [TearDown]
        public void RemoveTheDirectory()
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }

        [Test]
        public async Task WhatOneWritesAnotherDoesNotSee([Values("SQLite", "Postgres")] string kind)
        {
            var databases = await Task.WhenAll(Enumerable.Range(1, AskedForTogether).Select(_ => Task.Run(() => ACopy(kind))));
            var everyoneHasWritten = new Barrier(AskedForTogether);
            var seen = await Task.WhenAll(databases.Select((database, number) => Task.Factory.StartNew(() =>
            {
                Execute(database, $"CREATE TABLE IF NOT EXISTS written (by_whom text)");
                Execute(database, $"INSERT INTO written VALUES ('writer {number + 1}')");
                everyoneHasWritten.SignalAndWait();
                return string.Join(", ", Rows(database, "SELECT by_whom FROM written"));
            }, TaskCreationOptions.LongRunning)));

            Say($"{kind}: {AskedForTogether} askers at the same moment each got a database, each wrote its name, and after all had written each read:");
            for (var number = 0; number < seen.Length; number++)
            {
                Say($"  writer {number + 1} in {NameOf(databases[number])} read: {seen[number]}");
            }
        }

        [Test]
        public async Task ACopyNextToAFreshDatabase([Values("SQLite", "Postgres")] string kind)
        {
            var copy = Described(await ACopy(kind));
            var fresh = Described(await ByRunningTheMigrations(kind));
            var fromTheModel = Described(await FromTheModel(kind));

            Say($"{kind}                    copy   migrated just now   built from the model");
            foreach (var part in copy.Keys)
            {
                Say($"  {part,-24} {copy[part].Count,4}   {fresh[part].Count,17}   {fromTheModel[part].Count,20}");
            }

            Say($"  the last migration in the history: {copy["migration history"].DefaultIfEmpty("none").Max()} (copy), {fresh["migration history"].DefaultIfEmpty("none").Max()} (migrated just now)");
            Say("  the rows in the copy, all written by migrations:");
            foreach (var row in copy["rows"])
            {
                Say($"    {row}");
            }

            SayDifferences("differences between the copy and the database migrated just now", copy, fresh, "copy", "migrated just now");
            SayDifferences("for comparison, differences between the copy and a database built from the model", copy, fromTheModel, "copy", "from the model");

            var damaged = await ACopy(kind);
            Execute(damaged, """DROP INDEX "IX_ApiKeys_KeyDigest" """);
            Execute(damaged, """UPDATE "UnitCounter" SET "Next" = 7""");
            Execute(damaged, """DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = (SELECT max("MigrationId") FROM "__EFMigrationsHistory")""");
            SayDifferences("for comparison, differences after a copy was damaged on purpose (an index dropped, a row changed, the last migration taken off the history)", Described(damaged), fresh, "damaged copy", "migrated just now");
        }

        [Test]
        public async Task TheFirstUnitNumber([Values("SQLite", "Postgres")] string kind)
        {
            const string next = """SELECT "Next" FROM "UnitCounter" """;
            Say($"{kind}: the first unit number that a copy holds: {Rows(await ACopy(kind), next).Single()}");
            if (kind == "SQLite")
            {
                foreach (var template in Directory.GetFiles(AppContext.BaseDirectory, "template_*.db").OrderBy(File.GetLastWriteTimeUtc))
                {
                    var value = Rows((kind, $"Data Source=file:{template}?mode=ro&immutable=1;Pooling=False"), next).Single();
                    Say($"  stored next to the tests: {Path.GetFileName(template)}, which holds {value}{(Path.GetFileName(template) == TestDatabaseTemplate.FileName() ? "; the tests copy this one" : "; left by an earlier build")}");
                }
            }
        }

        [Test]
        public async Task StartsAServerOfItsOwn()
        {
            await SharedPostgresContainer.NewEmptyDatabaseAsync();
            await using var ownServer = new PostgreSqlBuilder("postgres:19-trixie").Build();
            await ownServer.StartAsync();
        }

        private void SayDifferences(string what, Dictionary<string, List<string>> left, Dictionary<string, List<string>> right, string leftName, string rightName)
        {
            const int shown = 8;
            var lines = left.Keys.SelectMany(part => left[part].Except(right[part]).Select(line => $"only in {leftName}: {part}: {line}")
                .Concat(right[part].Except(left[part]).Select(line => $"only in {rightName}: {part}: {line}"))).ToList();
            Say($"  {what}: {lines.Count}");
            foreach (var line in lines.Take(shown))
            {
                Say($"    {(line.Length > 230 ? line[..230] + " ..." : line)}");
            }

            if (lines.Count > shown)
            {
                Say($"    and {lines.Count - shown} more");
            }
        }

        private static Dictionary<string, List<string>> Described((string Kind, string ConnectionString) database)
        {
            var sqlite = database.Kind == "SQLite";
            var tables = Rows(database, sqlite
                ? "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name <> '__EFMigrationsHistory' AND name <> '__EFMigrationsLock' ORDER BY name"
                : "SELECT table_name::text FROM information_schema.tables WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory' ORDER BY 1");
            var hasHistory = Rows(database, sqlite
                ? "SELECT name FROM sqlite_master WHERE name = '__EFMigrationsHistory'"
                : "SELECT table_name::text FROM information_schema.tables WHERE table_schema = 'public' AND table_name = '__EFMigrationsHistory'").Count > 0;
            return new Dictionary<string, List<string>>
            {
                ["tables"] = tables,
                ["columns"] = sqlite
                    ? [.. tables.SelectMany(table => Rows(database, $"SELECT '{table}', name, type, CASE WHEN \"notnull\" THEN 'not null' ELSE 'null' END, 'default ' || COALESCE(dflt_value, 'none') FROM pragma_table_info('{table}')"))]
                    : Rows(database, "SELECT table_name::text, column_name::text, data_type::text, CASE is_nullable WHEN 'NO' THEN 'not null' ELSE 'null' END, 'default ' || COALESCE(column_default, CASE is_identity WHEN 'YES' THEN 'identity' END, 'none') FROM information_schema.columns WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory' ORDER BY table_name, ordinal_position"),
                ["indexes"] = sqlite
                    ? Rows(database, "SELECT sql FROM sqlite_master WHERE type = 'index' AND sql IS NOT NULL ORDER BY name")
                    : Rows(database, "SELECT indexdef FROM pg_indexes WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory' ORDER BY indexname"),
                ["keys and constraints"] = sqlite
                    ? [.. tables.SelectMany(table => Rows(database, $"SELECT '{table}', 'primary key', name FROM pragma_table_info('{table}') WHERE pk > 0")
                        .Concat(Rows(database, $"SELECT '{table}', \"from\", 'references', \"table\", COALESCE(\"to\", ''), on_delete FROM pragma_foreign_key_list('{table}')")))]
                    : Rows(database, "SELECT conrelid::regclass::text, conname::text, pg_get_constraintdef(oid) FROM pg_constraint WHERE connamespace = 'public'::regnamespace AND contype <> 'n' AND conrelid::regclass::text NOT LIKE '%__EFMigrationsHistory%' ORDER BY 1, 2"),
                ["migration history"] = hasHistory ? Rows(database, """SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY 1""") : [],
                ["rows"] = [.. tables.SelectMany(table => RowsWithNames(database, table))],
            };
        }

        private static async Task<(string, string)> ACopy(string kind)
        {
            if (kind == "Postgres")
            {
                return (kind, await SharedPostgresContainer.NewMigratedDatabaseAsync());
            }

            var file = NewFile();
            TestDatabaseTemplate.CopyTo(file);
            return (kind, $"Data Source={file};Pooling=False");
        }

        private static async Task<(string, string)> ByRunningTheMigrations(string kind)
        {
            var database = await Empty(kind);
            await using var context = ContextOn(database);
            await context.Database.MigrateAsync();
            return database;
        }

        private static async Task<(string, string)> FromTheModel(string kind)
        {
            var database = await Empty(kind);
            await using var context = ContextOn(database);
            await context.Database.EnsureCreatedAsync();
            return database;
        }

        private static async Task<(string, string)> Empty(string kind)
            => (kind, kind == "Postgres" ? await SharedPostgresContainer.NewEmptyDatabaseAsync() : $"Data Source={NewFile()};Pooling=False");

        private static string NewFile() => Path.Combine(directory, $"{Guid.NewGuid():N}.db");

        private static LighthouseAppContext ContextOn((string Kind, string ConnectionString) database)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>();
            _ = database.Kind == "Postgres"
                ? options.UseNpgsql(database.ConnectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres"))
                : options.UseSqlite(database.ConnectionString, DatabaseConfigurator.ConfigureSqlite);
            return new LighthouseAppContext(options.Options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);
        }

        private static string NameOf((string Kind, string ConnectionString) database)
            => database.Kind == "Postgres" ? new NpgsqlConnectionStringBuilder(database.ConnectionString).Database! : Path.GetFileName(new SqliteConnectionStringBuilder(database.ConnectionString).DataSource);

        private static DbConnection Open((string Kind, string ConnectionString) database)
        {
            DbConnection connection = database.Kind == "Postgres" ? new NpgsqlConnection(database.ConnectionString) : new SqliteConnection(database.ConnectionString);
            connection.Open();
            return connection;
        }

        private static void Execute((string, string) database, string sql)
        {
            using var connection = Open(database);
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private static List<string> Rows((string, string) database, string sql) => Read(database, sql, reader => string.Join(" ", Enumerable.Range(0, reader.FieldCount).Select(reader.GetValue)));

        private static List<string> RowsWithNames((string, string) database, string table)
            => Read(database, $"SELECT * FROM \"{table}\"", reader => $"{table}: {string.Join(", ", Enumerable.Range(0, reader.FieldCount).Select(column => $"{reader.GetName(column)} = {reader.GetValue(column)}"))}");

        private static List<string> Read((string, string) database, string sql, Func<DbDataReader, string> asText)
        {
            using var connection = Open(database);
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            using var reader = command.ExecuteReader();
            var rows = new List<string>();
            while (reader.Read())
            {
                rows.Add(asText(reader));
            }

            return rows;
        }

        private static void Say(string line) => File.AppendAllText(Environment.GetEnvironmentVariable("EXAMINE_SAYS")!, line + "\n");
    }

    /// <summary>Two tests that use one database on purpose, so the examiner sees how that shows up.</summary>
    [TestFixture]
    public class ExaminerSharesOneDatabaseOnPurpose
    {
        private static readonly string Shared = Path.Combine(Path.GetTempPath(), $"shared-on-purpose-{Guid.NewGuid():N}.db");

        [OneTimeSetUp]
        public void Copy() => TestDatabaseTemplate.CopyTo(Shared);

        [OneTimeTearDown]
        public void Remove() => TestDatabaseTemplate.DeleteWithLogFiles(Shared);

        [Test]
        public void FirstUser() => Use();

        [Test]
        public void SecondUser() => Use();

        private static void Use()
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite($"Data Source={Shared};Pooling=False", DatabaseConfigurator.ConfigureSqlite).Options;
            using var context = new LighthouseAppContext(options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);
            context.Database.OpenConnection();
        }
    }
}
