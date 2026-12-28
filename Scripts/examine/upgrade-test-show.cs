// Goes into the test project of a throwaway worktree only; see upgrade-test-show.sh.
// Upgrades the filled installation the upgrade test uses and writes what was stored before and after to the file
// EXAMINE_SAYS names. It judges nothing.
#pragma warning disable

using System.Reflection;
using Lighthouse.Backend.Tests.StoredData;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Npgsql;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    [TestFixture]
    [NonParallelizable]
    public class ExaminerLooksAtTheUpgrade
    {
        private const int Shown = 12;

        private static readonly (string Before, string After, string Key, string KeyAfter, string[] Columns)[] Samples =
        [
            ("Teams", "Units", "1", "1/1", ["Name", "DataRetrievalValue", "WorkItemTypes", "DoingStates", "ServiceLevelExpectationRange"]),
            ("Portfolios", "Units", "2", "2/2", ["Name", "DataRetrievalValue", "WorkItemTypes", "PercentileHistoryInDays"]),
            ("WorkItems", "WorkItems", "1", "1", ["ReferenceId", "Name", "State", "Tags", "StartedDate"]),
            ("Features", "Features", "2", "2", ["ReferenceId", "Name", "State", "Url"]),
            ("Deliveries", "Deliveries", "1", "1", ["Name", "Date"]),
            ("DeliveryNotes", "DeliveryNotes", "1", "1", ["Text", "AuthorDisplayName"]),
        ];

        [Test]
        public async Task OnSqlite()
        {
            var file = Path.Combine(Path.GetTempPath(), $"lighthouse-examine-{Guid.NewGuid():N}.db");
            try
            {
                await using var installation = await InstallationOfAnOlderRelease.UpgradedOnSqlite(file);
                await using var connection = new SqliteConnection($"Data Source={file};Pooling=False");
                await Show(installation, connection);
            }
            finally
            {
                TestDatabaseTemplate.DeleteWithLogFiles(file);
            }
        }

        [Test]
        public async Task OnPostgres()
        {
            var database = await SharedPostgresContainer.NewEmptyDatabaseAsync();
            await using var installation = await InstallationOfAnOlderRelease.UpgradedOnPostgres(database);
            await using var connection = new NpgsqlConnection(database);
            await Show(installation, connection);
        }

        private static async Task Show(InstallationOfAnOlderRelease installation, System.Data.Common.DbConnection connection)
        {
            await connection.OpenAsync();
            var history = new List<string>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY 1""";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    history.Add(reader.GetString(0));
                }
            }

            string StopOf(string constant)
            {
                var end = (string)typeof(InstallationOfAnOlderRelease).GetField(constant, BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()!;
                return history.Single(migration => migration.EndsWith(end, StringComparison.Ordinal));
            }

            Say($"filled first after the migration {StopOf("LastMigrationOfJuly")}, and again after {StopOf("LastMigrationOfNovember")}");
            Say($"after the last upgrade the history ends with {history[^1]}, {history.Count} migrations in all");

            var (first, last) = (installation.Upgrades[0], installation.Upgrades[^1]);
            Say($"{"rows per table",-40} older release   after the 1st upgrade   filled again   newest version");
            foreach (var table in installation.Upgrades.SelectMany(upgrade => upgrade.Before.Tables.Keys.Concat(upgrade.After.Tables.Keys)).Distinct().Order(StringComparer.Ordinal))
            {
                string Count(StoredData.StoredData data) => data.Tables.TryGetValue(table, out var stored) ? stored.Rows.Count.ToString() : "-";
                Say($"  {table,-38} {Count(first.Before),13}   {Count(first.After),21}   {Count(last.Before),12}   {Count(last.After),14}");
            }

            var empty = installation.Upgrades.SelectMany(upgrade => upgrade.Before.Tables.Where(table => table.Value.Rows.Count == 0).Select(table => $"{table.Key} before the upgrade to {upgrade.To}")).ToList();
            Say($"tables that held no row before an upgrade: {(empty.Count == 0 ? "none" : string.Join(", ", empty))}");

            Say("some rows, before the first upgrade that has them and after the last one:");
            foreach (var sample in Samples)
            {
                var before = installation.Upgrades.First(upgrade => upgrade.Before.Tables.ContainsKey(sample.Before)).Before.Tables[sample.Before];
                var old = before.Rows.Single(row => row.KeyOver(before.Key) == sample.Key);
                var after = installation.Now.Tables[sample.After];
                var now = after.Rows.SingleOrDefault(row => row.KeyOver(sample.After == "Units" ? ["LevelId", "Id"] : after.Key) == sample.KeyAfter);
                Say($"  {sample.Before} {sample.Key}{(sample.After == sample.Before ? "" : $", now {sample.After} {sample.KeyAfter} (level/number)")}{(now is null ? ": the row is gone" : "")}");
                foreach (var column in now is null ? [] : sample.Columns)
                {
                    Say($"    {column}: {old[column]}  ->  {now[column]}");
                }
            }

            foreach (var upgrade in installation.Upgrades)
            {
                var differences = upgrade.Differences();
                var onPurpose = differences.Where(difference => InstallationOfAnOlderRelease.ChangedOnPurpose.Any(change => change.Covers(upgrade.To, difference))).ToList();
                var others = differences.Except(onPurpose).ToList();
                Say($"the upgrade to {upgrade.To}: {upgrade.Before.Tables.Values.Sum(table => table.Rows.Count)} rows with {upgrade.Before.Tables.Values.Sum(table => table.Rows.Sum(row => row.Values.Count))} values compared");
                Say($"  different, and on the test's list of changes made on purpose: {onPurpose.Count}");
                foreach (var change in InstallationOfAnOlderRelease.ChangedOnPurpose.Where(change => change.UpgradeTo == upgrade.To))
                {
                    Say($"    {string.Join(" and ", change.Tables)}, {change.What}: {change.Reason}");
                }

                Say($"  different, and on no list: {others.Count}");
                foreach (var difference in others.Take(Shown))
                {
                    Say($"    {difference.Description}");
                }

                Say($"  references that no longer name the row they named: {upgrade.BrokenReferences().Count}");
            }
        }

        private static void Say(string line) => File.AppendAllText(Environment.GetEnvironmentVariable("EXAMINE_SAYS")!, line + "\n");
    }
}
