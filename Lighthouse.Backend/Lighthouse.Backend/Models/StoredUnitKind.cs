using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Models
{
    /// <summary>Translates between a unit and the kinds stored with an owner, a report or a permission scope. The stored values never change.</summary>
    public static class StoredUnitKind
    {
        // The stored kinds are named after the level they stand for, which is what lets every stored row keep its value.
        private static readonly Dictionary<string, LevelId> LevelsByKindName = new(StringComparer.Ordinal)
        {
            ["Team"] = LevelId.Team,
            ["Portfolio"] = LevelId.Portfolio,
        };

        public static UnitId UnitOf(OwnerType kind, int id) => UnitNamedBy(kind, id);

        public static UnitId UnitOf(ReportOwnerKind kind, int id) => UnitNamedBy(kind, id);

        public static UnitId UnitOf(PermissionScopeType kind, int id) => UnitNamedBy(kind, id);

        /// <summary>The stored owner kind of a unit: every upper unit, on any level, is stored with the kind of the level above the Teams.</summary>
        public static OwnerType OwnerTypeOf(UnitId unit) => unit.Level.IsUpper ? OwnerType.Portfolio : OwnerType.Team;

        /// <summary>The stored report owner kind of a unit: every upper unit, on any level, is stored with the kind of the level above the Teams.</summary>
        public static ReportOwnerKind ReportOwnerKindOf(UnitId unit) => unit.Level.IsUpper ? ReportOwnerKind.Portfolio : ReportOwnerKind.Team;

        public static PermissionScopeType PermissionScopeTypeOf(UnitId unit) => KindNamedBy<PermissionScopeType>(unit);

        /// <summary>The level number of the unit an owner kind names: always a level, because an owner is a unit.</summary>
        public static int LevelNumberOf(OwnerType kind) => LevelNamedBy(kind)?.Id ?? throw NoLevel(kind);

        /// <summary>The level number a permission scope names, or nothing for the whole system and for all units.</summary>
        public static int? LevelNumberOf(PermissionScopeType kind) => LevelNamedBy(kind)?.Id;

        /// <summary>The level number a refresh concerns. A forecast is run for a Portfolio, so it has the Portfolio's level.</summary>
        public static int LevelNumberOf(RefreshType kind) => kind == RefreshType.Forecast ? LevelId.Portfolio.Id : LevelNamedBy(kind)?.Id ?? throw NoLevel(kind);

        private static LevelId? LevelNamedBy<TKind>(TKind kind)
            where TKind : struct, Enum => LevelsByKindName.TryGetValue(kind.ToString(), out var level) ? level : null;

        private static ArgumentOutOfRangeException NoLevel<TKind>(TKind kind)
            where TKind : struct, Enum => new(nameof(kind), kind, $"The stored {typeof(TKind).Name} '{kind}' names no level. Decide '{kind}' where it is stored.");

        private static UnitId UnitNamedBy<TKind>(TKind kind, int id)
            where TKind : struct, Enum
            => new(LevelNamedBy(kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, $"The stored {typeof(TKind).Name} '{kind}' names no level, so it is not a unit. Decide '{kind}' where it is stored, and ask for a unit only for {string.Join(" or ", LevelsByKindName.Keys)}."), id);

        private static TKind KindNamedBy<TKind>(UnitId unit)
            where TKind : struct, Enum
        {
            var name = LevelsByKindName.FirstOrDefault(pair => pair.Value == unit.Level).Key;
            if (name is not null && Enum.TryParse<TKind>(name, ignoreCase: false, out var kind))
            {
                return kind;
            }

            throw new ArgumentOutOfRangeException(nameof(unit), unit.Level, $"The unit {unit.Number} names the level '{unit.Level}', which has no stored {typeof(TKind).Name}. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio.");
        }
    }
}
