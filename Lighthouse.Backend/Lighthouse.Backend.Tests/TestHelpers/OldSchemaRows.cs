using System.Data.Common;
using System.Globalization;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Writes a row into a database a migration test has rolled back, in the shape that old schema has. Today's model no
    /// longer maps every old table (Teams and Portfolios became one Units table), so a fixture that seeds before
    /// migrating forward names the old columns itself. A required column the row does not name gets a plain filler
    /// value of its type, so a fixture names only the columns its test reads.
    /// </summary>
    public static class OldSchemaRows
    {
        private sealed record OldColumn(string Name, string Type, bool Required, bool HasDefault, bool IsKey);

        /// <summary>
        /// The row of a unit built through today's domain, written to the old table: each value goes to the old column of
        /// the same name, and a value the old table has no column for is left out. For a fixture whose test compares
        /// what the unit computes before and after the upgrade, so the row has to hold what the built unit holds.
        /// </summary>
        public static Task<int> InsertAsync(LighthouseAppContext context, string table, Unit unit)
            => InsertAsync(context, table, (object)unit);

        /// <summary>
        /// A connection built through today's domain, with its field definitions, written to the old tables. The
        /// connection and each field take the ids the database gives them, so units built on the connection refer to it.
        /// </summary>
        public static async Task<int> InsertConnectionAsync(LighthouseAppContext context, WorkTrackingSystemConnection connection)
        {
            connection.Id = await InsertAsync(context, "WorkTrackingSystemConnections", (object)connection);
            foreach (var field in connection.AdditionalFieldDefinitions)
            {
                field.WorkTrackingSystemConnectionId = connection.Id;
                field.Id = await InsertAsync(context, context.Model.FindEntityType(field.GetType())!.GetTableName()!, (object)field);
            }

            return connection.Id;
        }

        private static async Task<int> InsertAsync(LighthouseAppContext context, string table, object entity)
        {
            var entry = context.Entry(entity);
            await context.Database.OpenConnectionAsync();
            List<OldColumn> columns;
            try
            {
                columns = await ColumnsOf(context.Database.GetDbConnection(), table, context.Database.IsNpgsql());
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }

            var values = new Dictionary<string, object?>();
            foreach (var property in entry.Metadata.GetProperties().Where(property => !property.IsShadowProperty() && !property.IsPrimaryKey()))
            {
                var column = property.GetColumnName();
                if (columns.Exists(old => old.Name == column && !old.IsKey))
                {
                    var value = entry.Property(property.Name).CurrentValue;
                    var converter = property.GetTypeMapping().Converter;
                    values[column] = value is not null && converter is not null ? converter.ConvertToProvider(value) : value;
                }
            }

            // A unit that is not tracked has its connection only through the navigation.
            if (entity is Unit { StoredOn: { } connection } && values.ContainsKey("WorkTrackingSystemConnectionId"))
            {
                values["WorkTrackingSystemConnectionId"] = connection.Id;
            }

            return await InsertAsync(context, table, values);
        }

        /// <returns>The id the database gave the row.</returns>
        public static async Task<int> InsertAsync(LighthouseAppContext context, string table, IReadOnlyDictionary<string, object?> values)
        {
            await context.Database.OpenConnectionAsync();
            try
            {
                var connection = context.Database.GetDbConnection();
                var columns = await ColumnsOf(connection, table, context.Database.IsNpgsql());
                var unknown = values.Keys.Where(name => !columns.Exists(column => column.Name == name)).ToList();
                if (unknown.Count > 0)
                {
                    throw new InvalidOperationException($"Table {table} of the rolled-back schema has no column {string.Join(", ", unknown)}. Name only columns the schema the test migrates from has; check the migration the fixture rolls back to.");
                }

                var written = columns
                    .Where(column => values.ContainsKey(column.Name) || (column.Required && !column.HasDefault && !column.IsKey))
                    .Select(column => (column.Name, Value: values.TryGetValue(column.Name, out var value) ? value : FillerFor(table, column)))
                    .ToList();

                await using var command = connection.CreateCommand();
                command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
                command.CommandText = $"INSERT INTO \"{table}\" ({string.Join(", ", written.Select(column => $"\"{column.Name}\""))}) "
                    + $"VALUES ({string.Join(", ", written.Select((_, index) => $"@p{index}"))}) RETURNING \"Id\"";
                foreach (var (column, index) in written.Select((column, index) => (column, index)))
                {
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = $"@p{index}";
                    parameter.Value = column.Value ?? DBNull.Value;
                    command.Parameters.Add(parameter);
                }

                return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }

        private static async Task<List<OldColumn>> ColumnsOf(DbConnection connection, string table, bool onPostgres)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = onPostgres
                ? """
                  SELECT column_name, CASE WHEN data_type = 'ARRAY' THEN 'array' ELSE data_type END,
                         CASE WHEN is_nullable = 'NO' THEN 1 ELSE 0 END,
                         CASE WHEN column_default IS NULL THEN 0 ELSE 1 END,
                         CASE WHEN is_identity = 'YES' THEN 1 ELSE 0 END
                  FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = @table
                  """
                : """SELECT name, type, "notnull", CASE WHEN dflt_value IS NULL THEN 0 ELSE 1 END, pk FROM pragma_table_info(@table)""";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@table";
            parameter.Value = table;
            command.Parameters.Add(parameter);

            var columns = new List<OldColumn>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                columns.Add(new OldColumn(reader.GetString(0), reader.GetString(1).ToLowerInvariant(),
                    Convert.ToInt32(reader.GetValue(2), CultureInfo.InvariantCulture) == 1,
                    Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture) == 1,
                    Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture) >= 1));
            }

            if (columns.Count == 0)
            {
                throw new InvalidOperationException($"The rolled-back schema has no table {table}. Seed only tables the migration the fixture rolls back to has.");
            }

            return columns;
        }

        private static object FillerFor(string table, OldColumn column) => column.Type switch
        {
            var type when type.Contains("bool", StringComparison.Ordinal) => false,
            var type when type.Contains("int", StringComparison.Ordinal) => 0,
            var type when type.Contains("char", StringComparison.Ordinal) || type.Contains("text", StringComparison.Ordinal) => string.Empty,
            var type when type.Contains("real", StringComparison.Ordinal) || type.Contains("double", StringComparison.Ordinal) || type.Contains("numeric", StringComparison.Ordinal) => 0.0,
            var type when type.Contains("without time zone", StringComparison.Ordinal) => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified),
            var type when type.Contains("timestamp", StringComparison.Ordinal) || type.Contains("date", StringComparison.Ordinal) => DateTime.UtcNow,
            "uuid" => Guid.NewGuid(),
            "array" => Array.Empty<string>(),
            _ => throw new InvalidOperationException($"Column {table}.{column.Name} is required and of type {column.Type}, which has no filler. Name the column's value in the row, or add a filler for the type here."),
        };
    }
}
