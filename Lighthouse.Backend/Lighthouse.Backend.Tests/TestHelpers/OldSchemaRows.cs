using System.Globalization;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Writes a connection with plain SQL for a scenario that starts from an older release: only the rows of the connection
    /// and its fields, without its options or anything else that saving it through today's code would add.
    /// </summary>
    public static class OldSchemaRows
    {
        /// <summary>
        /// A connection built through today's domain, with its field definitions, written to the old tables. The
        /// connection and each field take the ids the database gives them, so units built on the connection refer to it.
        /// </summary>
        public static async Task<int> InsertConnectionAsync(LighthouseAppContext context, WorkTrackingSystemConnection connection)
        {
            connection.Id = await InsertAsync(context, connection);
            foreach (var field in connection.AdditionalFieldDefinitions)
            {
                field.WorkTrackingSystemConnectionId = connection.Id;
                field.Id = await InsertAsync(context, field);
            }

            return connection.Id;
        }

        /// <returns>The id the database gave the row.</returns>
        private static async Task<int> InsertAsync(LighthouseAppContext context, object entity)
        {
            var entry = context.Entry(entity);
            var properties = entry.Metadata.GetProperties().Where(property => !property.IsShadowProperty() && !property.IsPrimaryKey()).ToList();

            await context.Database.OpenConnectionAsync();
            try
            {
                await using var command = context.Database.GetDbConnection().CreateCommand();
                command.CommandText = $"INSERT INTO \"{entry.Metadata.GetTableName()}\" ({string.Join(", ", properties.Select(property => $"\"{property.GetColumnName()}\""))}) "
                    + $"VALUES ({string.Join(", ", properties.Select((_, index) => $"@p{index}"))}) RETURNING \"Id\"";
                foreach (var (index, property) in properties.Index())
                {
                    var value = entry.Property(property.Name).CurrentValue;
                    var converter = property.GetTypeMapping().Converter;
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = $"@p{index}";
                    parameter.Value = (value is not null && converter is not null ? converter.ConvertToProvider(value) : value) ?? DBNull.Value;
                    command.Parameters.Add(parameter);
                }

                return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }
    }
}
