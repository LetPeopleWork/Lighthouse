using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Data
{
    /// <summary>
    /// A row that names a unit names it by level and number, since the units of every level share one table keyed by
    /// both. The level is a column of the row's own: it always holds the one level the reference allows, which the
    /// database checks, and it defaults to that level, so a writer that sets only the number still names the right unit.
    /// </summary>
    public static class UnitLevelColumn
    {
        /// <returns>The two foreign key properties, level first, in the order of the units table's key.</returns>
        public static string[] For<TEntity>(EntityTypeBuilder<TEntity> entity, string numberProperty, LevelId level, string? levelColumn = null, bool nullable = false)
            where TEntity : class
            => For((EntityTypeBuilder)entity, numberProperty, level, levelColumn, nullable);

        /// <returns>The two foreign key properties, level first, in the order of the units table's key.</returns>
        public static string[] For(EntityTypeBuilder entity, string numberProperty, LevelId level, string? levelColumn = null, bool nullable = false)
        {
            var levelProperty = levelColumn ?? LevelColumnOf(numberProperty);
            var table = entity.Metadata.GetTableName() ?? entity.Metadata.ClrType.Name;
            var allowed = level.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (nullable)
            {
                entity.Property<int?>(levelProperty).HasDefaultValue(level.Id).HasValueGenerator((_, _) => new UnitLevelValueGenerator(level.Id));
                entity.ToTable(t => t.HasCheckConstraint($"CK_{table}_{levelProperty}", $"\"{levelProperty}\" IS NULL OR \"{levelProperty}\" = {allowed}"));
            }
            else
            {
                entity.Property<int>(levelProperty).HasDefaultValue(level.Id).HasValueGenerator((_, _) => new UnitLevelValueGenerator(level.Id));
                entity.ToTable(t => t.HasCheckConstraint($"CK_{table}_{levelProperty}", $"\"{levelProperty}\" = {allowed}"));
            }

            return [levelProperty, numberProperty];
        }

        /// <summary>TeamId names its level in TeamLevelId, OwningTeamId in OwningTeamLevelId, PortfoliosId in PortfoliosLevelId.</summary>
        public static string LevelColumnOf(string numberProperty)
            => numberProperty.EndsWith("Id", StringComparison.Ordinal) ? $"{numberProperty[..^2]}LevelId" : $"{numberProperty}LevelId";
    }
}
