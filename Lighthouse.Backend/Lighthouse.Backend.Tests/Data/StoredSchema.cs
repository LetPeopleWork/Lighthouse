using System.Data.Common;
using System.Globalization;
using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.StoredData
{
    internal sealed record ForeignKey(string Parent, IReadOnlyList<(string Child, string Parent)> Columns);

    /// <summary>
    /// Reads and writes the stored tables in plain SQL on either provider, so a table the model no longer maps is
    /// still seen as it is. Missing values of a column that cannot be empty are filled with a neutral value of its
    /// type, so a seed names only what the scenario is about.
    /// </summary>
    internal sealed class StoredSchema(ServiceProvider services)
    {
        private static readonly DateTime Neutral = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly Dictionary<string, int> highestIdInserted = [];

        private HashSet<string> tablesSeen = [];

        private bool? onSqlite;

        public bool KnowsTable(string table) => tablesSeen.Contains(table);

        public async Task<IReadOnlyList<string>> Tables()
        {
            var tables = await Scalars(await IsSqlite()
                ? """SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE '__EF%'"""
                : """SELECT table_name::text FROM information_schema.tables WHERE table_schema = current_schema() AND table_type = 'BASE TABLE' AND table_name NOT LIKE '__EF%'""");
            tablesSeen = tables.Select(table => (string)table!).ToHashSet();
            return [.. tablesSeen.Order(StringComparer.Ordinal)];
        }

        public async Task<IReadOnlyList<string>> PrimaryKeyOf(string table)
        {
            var columns = await Scalars(await IsSqlite()
                ? $"SELECT name FROM pragma_table_info('{table}') WHERE pk > 0 ORDER BY pk"
                : $"""
                   SELECT a.attname::text FROM pg_index i JOIN pg_class t ON t.oid = i.indrelid JOIN pg_namespace n ON n.oid = t.relnamespace
                   CROSS JOIN LATERAL unnest(i.indkey) WITH ORDINALITY AS k(attnum, ord) JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = k.attnum
                   WHERE i.indisprimary AND t.relname = '{table}' AND n.nspname = current_schema() ORDER BY k.ord
                   """);
            return [.. columns.Select(column => (string)column!)];
        }

        public async Task<IReadOnlyList<ForeignKey>> ForeignKeysOf(string table)
        {
            var rows = await Query(await IsSqlite()
                ? $"""SELECT id, "table", "from", "to" FROM pragma_foreign_key_list('{table}') ORDER BY id, seq"""
                : $"""
                   SELECT c.conname::text, p.relname::text, a.attname::text, pa.attname::text FROM pg_constraint c
                   JOIN pg_class t ON t.oid = c.conrelid JOIN pg_class p ON p.oid = c.confrelid JOIN pg_namespace n ON n.oid = t.relnamespace
                   CROSS JOIN LATERAL unnest(c.conkey, c.confkey) WITH ORDINALITY AS k(child, parent, ord)
                   JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k.child JOIN pg_attribute pa ON pa.attrelid = c.confrelid AND pa.attnum = k.parent
                   WHERE c.contype = 'f' AND t.relname = '{table}' AND n.nspname = current_schema() ORDER BY c.conname, k.ord
                   """);
            var foreignKeys = new List<ForeignKey>();
            foreach (var group in rows.GroupBy(row => Convert.ToString(row[0], CultureInfo.InvariantCulture)))
            {
                var parent = (string)group.First()[1]!;
                var parentKey = await PrimaryKeyOf(parent);
                var pairs = group.Select((row, position) => ((string)row[2]!, row[3] as string ?? parentKey[position])).ToList();
                foreignKeys.Add(new ForeignKey(parent, pairs));
            }

            return foreignKeys;
        }

        public async Task<IReadOnlyList<Dictionary<string, object?>>> Rows(string table, IReadOnlyList<string> columns)
        {
            var rows = await Query($"""SELECT {string.Join(", ", columns.Select(column => $"\"{column}\""))} FROM "{table}" """);
            return [.. rows.Select(row => columns.Select((column, position) => (column, row[position])).ToDictionary(pair => pair.column, pair => pair.Item2))];
        }

        public async Task<IReadOnlyList<int>> NumbersIn(string table)
            => [.. (await Rows(table, ["Id"])).Select(row => Convert.ToInt32(row["Id"], CultureInfo.InvariantCulture))];

        /// <summary>The units stored in the units table, or none when there is no such table.</summary>
        public async Task<IReadOnlyList<string>> UnitsIn(string unitsTable)
        {
            if (!(await Tables()).Contains(unitsTable))
            {
                return [];
            }

            return [.. (await Rows(unitsTable, ["LevelId", "Id"])).Select(row => $"unit ({Convert.ToInt32(row["LevelId"], CultureInfo.InvariantCulture)}, {Convert.ToInt32(row["Id"], CultureInfo.InvariantCulture)})")];
        }

        /// <summary>Whether a table outside the excluded ones, keyed into the units table, holds a row for this unit with this value.</summary>
        public async Task<bool> SomeRecordOfTheUnitHolds(string unit, string value, string unitsTable, IReadOnlyCollection<string> excluded)
        {
            foreach (var table in (await Tables()).Where(table => !excluded.Contains(table)))
            {
                foreach (var foreignKey in (await ForeignKeysOf(table)).Where(key => key.Parent == unitsTable))
                {
                    var allColumns = await ColumnsOf(table);
                    var rows = await Rows(table, [.. allColumns.Select(column => column.Name)]);
                    var level = foreignKey.Columns.First(pair => pair.Parent == "LevelId").Child;
                    var number = foreignKey.Columns.First(pair => pair.Parent == "Id").Child;
                    if (rows.Any(row => $"unit ({Convert.ToInt32(row[level], CultureInfo.InvariantCulture)}, {Convert.ToInt32(row[number], CultureInfo.InvariantCulture)})" == unit
                                        && row.Values.Any(stored => stored is string text && text == value)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public async Task Insert(string table, Dictionary<string, object?> given)
        {
            var sqlite = await IsSqlite();
            var columns = await ColumnsOf(table);
            var values = new List<(string Column, object? Value, string Type)>();
            foreach (var column in columns)
            {
                if (given.TryGetValue(column.Name, out var value))
                {
                    values.Add((column.Name, value, column.Type));
                }
                else if (column.NotNull && !column.HasDefault)
                {
                    values.Add((column.Name, NeutralValueOf(column.Type, sqlite), column.Type));
                }
            }

            var unknown = given.Keys.Except(columns.Select(column => column.Name)).ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidOperationException($"The seed names columns that {table} does not have in the previous release: {string.Join(", ", unknown)}.");
            }

            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await Opened(context);
            await using var command = connection.CreateCommand();
            command.CommandText = $"""INSERT INTO "{table}" ({string.Join(", ", values.Select(value => $"\"{value.Column}\""))}) VALUES ({string.Join(", ", values.Select((value, position) => Placeholder(position, value.Type, sqlite)))})""";
            for (var position = 0; position < values.Count; position++)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = $"@p{position}";
                parameter.Value = Bound(values[position].Value, values[position].Type, sqlite) ?? DBNull.Value;
                command.Parameters.Add(parameter);
            }

            await command.ExecuteNonQueryAsync();

            if (given.TryGetValue("Id", out var id) && id is int number)
            {
                highestIdInserted[table] = Math.Max(number, highestIdInserted.GetValueOrDefault(table));
            }
        }

        /// <summary>Where the database had given the ids itself, its sequence would stand at the highest one; Postgres does not move it for an id given in the insert.</summary>
        public async Task SetSequencesToTheHighestNumberStored()
        {
            if (await IsSqlite())
            {
                return;
            }

            foreach (var (table, highest) in highestIdInserted)
            {
                await Execute($"""SELECT setval(pg_get_serial_sequence('"{table}"', 'Id'), {highest}) WHERE pg_get_serial_sequence('"{table}"', 'Id') IS NOT NULL""");
            }
        }

        /// <summary>
        /// An earlier release rebuilt tables on SQLite, and a rebuild restarts the table's sequence from the rows left in
        /// it: a deleted unit that roles or snapshots still name is then no longer remembered by the sequence. Postgres
        /// keeps its sequence, so there the deleted number is still remembered.
        /// </summary>
        public async Task ForgetDeletedNumbersAsATableRebuildDoesOnSqlite(string table)
        {
            if (await IsSqlite())
            {
                await Execute($"""UPDATE sqlite_sequence SET seq = (SELECT MAX("Id") FROM "{table}") WHERE name = '{table}'""");
            }
        }

        public async Task Execute(string sql)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await Opened(context);
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<(string Name, string Type, bool NotNull, bool HasDefault)>> ColumnsOf(string table)
        {
            var rows = await Query(await IsSqlite()
                ? $"SELECT name, type, \"notnull\", dflt_value FROM pragma_table_info('{table}')"
                : $"""SELECT column_name::text, data_type::text, CASE WHEN is_nullable = 'NO' THEN 1 ELSE 0 END, COALESCE(column_default, CASE WHEN is_identity = 'YES' THEN 'identity' END) FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = '{table}' ORDER BY ordinal_position""");
            return [.. rows.Select(row => ((string)row[0]!, ((string)row[1]!).ToUpperInvariant(), Convert.ToInt64(row[2], CultureInfo.InvariantCulture) == 1, row[3] is not null))];
        }

        private static object NeutralValueOf(string type, bool sqlite)
        {
            if (sqlite)
            {
                return type.Contains("INT", StringComparison.Ordinal) ? 0L : type is "REAL" or "NUMERIC" ? 0.0 : "[]";
            }

            return type switch
            {
                "INTEGER" or "BIGINT" or "SMALLINT" => 0,
                "DOUBLE PRECISION" or "REAL" or "NUMERIC" => 0.0,
                "BOOLEAN" => false,
                "UUID" => Guid.NewGuid(),
                "TIMESTAMP WITH TIME ZONE" or "TIMESTAMP WITHOUT TIME ZONE" or "DATE" => Neutral,
                "INTERVAL" => TimeSpan.Zero,
                "BYTEA" => Array.Empty<byte>(),
                "ARRAY" => Array.Empty<string>(),
                _ => "[]",
            };
        }

        private static string Placeholder(int position, string type, bool sqlite)
            => !sqlite && type is "JSON" or "JSONB" ? $"CAST(@p{position} AS {type.ToLowerInvariant()})" : $"@p{position}";

        private static object? Bound(object? value, string type, bool sqlite) => value switch
        {
            Guid guid when sqlite => guid.ToString().ToUpperInvariant(),
            string[] list when sqlite => System.Text.Json.JsonSerializer.Serialize(list),
            // A seed shared with SQLite gives a list as SQLite stores it, JSON text; Postgres stores it as an array.
            string json when !sqlite && (type.Equals("ARRAY", StringComparison.OrdinalIgnoreCase) || type.EndsWith("[]", StringComparison.Ordinal)) => System.Text.Json.JsonSerializer.Deserialize<string[]>(json),
            DateTime date when sqlite => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            DateTime date when type == "TIMESTAMP WITHOUT TIME ZONE" => DateTime.SpecifyKind(date, DateTimeKind.Unspecified),
            DateTime date when type == "DATE" => DateOnly.FromDateTime(date),
            int number when !sqlite && type == "BOOLEAN" => number != 0,
            bool flag when !sqlite && type is "INTEGER" or "SMALLINT" or "BIGINT" => flag ? 1 : 0,
            _ => value,
        };

        private async Task<IReadOnlyList<object?>> Scalars(string sql) => [.. (await Query(sql)).Select(row => row[0])];

        private async Task<IReadOnlyList<object?[]>> Query(string sql)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await Opened(context);
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await using var reader = await command.ExecuteReaderAsync();
            var rows = new List<object?[]>();
            while (await reader.ReadAsync())
            {
                var row = new object?[reader.FieldCount];
                for (var position = 0; position < reader.FieldCount; position++)
                {
                    row[position] = reader.IsDBNull(position) ? null : reader.GetValue(position);
                }

                rows.Add(row);
            }

            return rows;
        }

        private async Task<bool> IsSqlite()
        {
            if (onSqlite is null)
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                onSqlite = context.Database.IsSqlite();
            }

            return onSqlite.Value;
        }

        private static async Task<DbConnection> Opened(LighthouseAppContext context)
        {
            var connection = context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync();
            }

            return connection;
        }
    }
}
