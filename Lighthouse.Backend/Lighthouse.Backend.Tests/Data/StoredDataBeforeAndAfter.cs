namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>Something a migration does to stored data on purpose: to the values of one column, or to whole rows.</summary>
    /// <param name="What">A column, or <see cref="StoredDifference.RowsGone"/> or <see cref="StoredDifference.RowsAdded"/>.</param>
    internal sealed record IntendedChange(string UpgradeTo, IReadOnlyList<string> Tables, string What, string Reason)
    {
        public bool Covers(string upgradeTo, StoredDifference difference)
            => UpgradeTo == upgradeTo && Tables.Contains(difference.Table) && What == difference.What;

        public override string ToString() => $"{string.Join(" and ", Tables)}, {What}, in the upgrade to {UpgradeTo} ({Reason})";
    }

    /// <summary>
    /// A stored row that is gone or was not there before, or a stored value that is not the same. The table and the column
    /// are those of the older release.
    /// </summary>
    internal sealed record StoredDifference(string Table, string What, string Description)
    {
        public const string RowsGone = "rows that go";

        public const string RowsAdded = "rows that are new";
    }

    /// <summary>A start of Lighthouse on data it does not accept: what it said, and everything stored before and after it.</summary>
    internal sealed record RefusedStart(string? Message, StoredData Before, StoredData After);

    internal sealed record StoredRow(IReadOnlyDictionary<string, string?> Values)
    {
        public string? this[string column] => Values.GetValueOrDefault(column);

        public string KeyOver(IEnumerable<string> columns) => string.Join("/", columns.Select(column => this[column]));
    }

    internal sealed record StoredTable(IReadOnlyList<string> Key, IReadOnlyList<string> Columns, IReadOnlyList<StoredRow> Rows, IReadOnlyList<ForeignKey> ForeignKeys);

    /// <summary>Every row of every table, each value as text in a form that is the same on both databases.</summary>
    internal sealed record StoredData(IReadOnlyDictionary<string, StoredTable> Tables)
    {
        public IReadOnlyList<StoredRow> Rows(string table) => Tables[table].Rows;
    }

    /// <summary>One upgrade: everything stored before it and after it.</summary>
    internal sealed record Upgrade(string To, StoredData Before, StoredData After)
    {
        private static readonly string[] KeyOfAUnit = ["LevelId", "Id"];

        // The first upgrade that puts the units of every level into one table. Later ones compare that table like any other.
        private bool MovesTheUnits => !Before.Tables.ContainsKey(InstallationOfAnOlderRelease.Units) && After.Tables.ContainsKey(InstallationOfAnOlderRelease.Units);

        /// <summary>
        /// Every stored value that is not the same after the upgrade, every row that is gone and every row that is new in a
        /// table that was there before. A unit is looked up in its old table and also in the one table that holds the units
        /// of every level since.
        /// </summary>
        public IReadOnlyList<StoredDifference> Differences()
        {
            var differences = new List<StoredDifference>();
            foreach (var (name, before) in Before.Tables)
            {
                differences.AddRange(DifferencesIn(name, before, name, before.Key, row => row.KeyOver(before.Key)));
                if (After.Tables.TryGetValue(name, out var after))
                {
                    differences.AddRange(NewRowsIn(name, after, before.Key, before.Rows.Select(row => row.KeyOver(before.Key))));
                }
            }

            if (MovesTheUnits)
            {
                string[] oldTables = [InstallationOfAnOlderRelease.Leaf, InstallationOfAnOlderRelease.Upper];
                foreach (var name in oldTables)
                {
                    differences.AddRange(DifferencesIn(name, Before.Tables[name], InstallationOfAnOlderRelease.Units, KeyOfAUnit, row => KeyAsAUnit(name, row)));
                }

                differences.AddRange(NewRowsIn(
                    InstallationOfAnOlderRelease.Units,
                    After.Tables[InstallationOfAnOlderRelease.Units],
                    KeyOfAUnit,
                    oldTables.SelectMany(name => Before.Rows(name).Select(row => KeyAsAUnit(name, row)))));
            }

            return differences;
        }

        /// <summary>
        /// Every reference that names no stored row after the upgrade, that is no longer kept by the database, or that names a
        /// unit on another level than before.
        /// </summary>
        public IReadOnlyList<string> BrokenReferences()
        {
            var broken = new List<string>();
            foreach (var (name, table) in After.Tables)
            {
                broken.AddRange(table.ForeignKeys.SelectMany(key => RowsNamingNothing(name, table, key)));
            }

            foreach (var (name, table) in Before.Tables.Where(table => After.Tables.ContainsKey(table.Key)))
            {
                broken.AddRange(table.ForeignKeys.SelectMany(key => ReferencesThatMoved(name, key)));
            }

            return broken;
        }

        private static string KeyAsAUnit(string oldTable, StoredRow row) => $"{LevelOf(oldTable)}/{row["Id"]}";

        // A key that was stored once and is stored twice now counts as one new row.
        private static IEnumerable<StoredDifference> NewRowsIn(string name, StoredTable after, IReadOnlyList<string> key, IEnumerable<string> keysBefore)
        {
            var storedBefore = keysBefore.CountBy(stored => stored).ToDictionary();
            return after.Rows
                .GroupBy(row => row.KeyOver(key))
                .SelectMany(rows => rows.Skip(storedBefore.GetValueOrDefault(rows.Key)))
                .Select(row => new StoredDifference(name, StoredDifference.RowsAdded, $"table {name}, row {row.KeyOver(key)}: the row was not there before"));
        }

        private static string LevelOf(string table) => table == InstallationOfAnOlderRelease.Leaf ? "1" : "2";

        private IEnumerable<StoredDifference> DifferencesIn(string name, StoredTable before, string nameNow, IReadOnlyList<string> keyNow, Func<StoredRow, string> keyOf)
        {
            if (!After.Tables.TryGetValue(nameNow, out var after))
            {
                if (before.Rows.Count > 0)
                {
                    yield return new StoredDifference(name, StoredDifference.RowsGone, $"table {name} is gone, with {before.Rows.Count} rows");
                }

                yield break;
            }

            var rowsNow = after.Rows.ToLookup(row => row.KeyOver(keyNow));
            foreach (var row in before.Rows)
            {
                var key = keyOf(row);
                if (rowsNow[key].FirstOrDefault() is not { } now)
                {
                    yield return new StoredDifference(name, StoredDifference.RowsGone, $"table {nameNow}, row {key}: the row is gone");
                    continue;
                }

                foreach (var (column, value) in row.Values.Where(stored => now[stored.Key] != stored.Value))
                {
                    var held = after.Columns.Contains(column) ? $"holds {now[column] ?? "nothing"}" : "is gone";
                    yield return new StoredDifference(name, column, $"table {nameNow}, row {key}, column {column}: held {value ?? "nothing"}, now {held}");
                }
            }
        }

        private IEnumerable<string> RowsNamingNothing(string name, StoredTable table, ForeignKey key)
        {
            var parents = After.Rows(key.Parent).Select(row => row.KeyOver(key.Columns.Select(pair => pair.Parent))).ToHashSet();
            return table.Rows
                .Where(row => key.Columns.All(pair => row[pair.Child] is not null))
                .Select(row => (Row: row, Names: row.KeyOver(key.Columns.Select(pair => pair.Child))))
                .Where(reference => !parents.Contains(reference.Names))
                .Select(reference => $"table {name}, row {reference.Row.KeyOver(table.Key)}: names {key.Parent} {reference.Names}, which is not stored");
        }

        private IEnumerable<string> ReferencesThatMoved(string name, ForeignKey before)
        {
            var column = before.Columns[^1].Child;
            var table = After.Tables[name];
            var namesAUnit = before.Parent is InstallationOfAnOlderRelease.Leaf or InstallationOfAnOlderRelease.Upper;
            var now = table.ForeignKeys.FirstOrDefault(key => key.Columns.Any(pair => pair.Child == column) && (key.Parent == before.Parent || (namesAUnit && key.Parent == InstallationOfAnOlderRelease.Units)));
            if (now is null)
            {
                return [$"table {name}, column {column}: the database no longer ties it to {before.Parent}"];
            }

            if (now.Parent == before.Parent)
            {
                return [];
            }

            var levelColumn = now.Columns.Single(pair => pair.Parent == "LevelId").Child;
            return table.Rows
                .Where(row => row[column] is not null && row[levelColumn] != LevelOf(before.Parent))
                .Select(row => $"table {name}, row {row.KeyOver(table.Key)}: named unit {row[column]} on level {LevelOf(before.Parent)}, now names it on level {row[levelColumn] ?? "none"}");
        }
    }
}
