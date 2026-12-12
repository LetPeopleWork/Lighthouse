using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Models
{
    /// <summary>Translates between a unit and the kinds stored with an owner, a report or a permission scope. The stored values never change.</summary>
    public static class StoredUnitKind
    {
        private static readonly string[] LevelKeys = [UnitId.TeamLevel, UnitId.PortfolioLevel];

        public static UnitId UnitOf(OwnerType kind, int id) => UnitNamedBy(kind, id);

        public static UnitId UnitOf(ReportOwnerKind kind, int id) => UnitNamedBy(kind, id);

        public static UnitId UnitOf(PermissionScopeType kind, int id) => UnitNamedBy(kind, id);

        public static OwnerType OwnerTypeOf(UnitId unit) => KindNamedBy<OwnerType>(unit);

        public static ReportOwnerKind ReportOwnerKindOf(UnitId unit) => KindNamedBy<ReportOwnerKind>(unit);

        public static PermissionScopeType PermissionScopeTypeOf(UnitId unit) => KindNamedBy<PermissionScopeType>(unit);

        /// <summary>The level number of the unit an owner kind names: always a level, because an owner is a unit.</summary>
        public static int LevelNumberOf(OwnerType kind) => LevelNumberNamedBy(kind) ?? throw NoLevel(kind);

        /// <summary>The level number a permission scope names, or nothing for the whole system and for all units.</summary>
        public static int? LevelNumberOf(PermissionScopeType kind) => LevelNumberNamedBy(kind);

        /// <summary>The level number a refresh concerns. A forecast is run for a Portfolio, so it has the Portfolio's level.</summary>
        public static int LevelNumberOf(RefreshType kind) => kind == RefreshType.Forecast ? UnitId.LevelNumberOf(UnitId.PortfolioLevel)!.Value : LevelNumberNamedBy(kind) ?? throw NoLevel(kind);

        private static int? LevelNumberNamedBy<TKind>(TKind kind)
            where TKind : struct, Enum => UnitId.LevelNumberOf(kind.ToString());

        private static ArgumentOutOfRangeException NoLevel<TKind>(TKind kind)
            where TKind : struct, Enum => new(nameof(kind), kind, $"The stored {typeof(TKind).Name} '{kind}' names no level. Decide '{kind}' where it is stored.");

        // The stored kinds and the level keys share their names, which is what lets every stored row keep its value.
        private static UnitId UnitNamedBy<TKind>(TKind kind, int id)
            where TKind : struct, Enum
        {
            var level = kind.ToString();
            if (!LevelKeys.Contains(level, StringComparer.Ordinal))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, $"The stored {typeof(TKind).Name} '{kind}' names no level, so it is not a unit. Decide '{kind}' where it is stored, and ask for a unit only for {string.Join(" or ", LevelKeys)}.");
            }

            return new UnitId(level, id);
        }

        private static TKind KindNamedBy<TKind>(UnitId unit)
            where TKind : struct, Enum
        {
            if (LevelKeys.Contains(unit.Level, StringComparer.Ordinal) && Enum.TryParse<TKind>(unit.Level, ignoreCase: false, out var kind))
            {
                return kind;
            }

            throw new ArgumentOutOfRangeException(nameof(unit), unit.Level, $"The unit {unit.Number} names the level '{unit.Level}', which has no stored {typeof(TKind).Name}. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio.");
        }
    }
}
