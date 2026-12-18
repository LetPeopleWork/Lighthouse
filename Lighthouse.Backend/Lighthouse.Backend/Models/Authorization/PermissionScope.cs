namespace Lighthouse.Backend.Models.Authorization
{
    /// <summary>
    /// Where a role holds: the organisation, all units, or one unit named by its own level and number. A stored row that
    /// names none of these is Unreadable and grants nothing, so a numbered System row never makes its holder System Admin.
    /// </summary>
    public abstract record PermissionScope
    {
        private PermissionScope()
        {
        }

        public static PermissionScope TheOrganisation { get; } = new Organisation();

        public static PermissionScope AllUnits { get; } = new EveryUnit();

        public static PermissionScope Unreadable { get; } = new NamesNothing();

        public static PermissionScope On(UnitId unit) => new OnUnit(unit);

        /// <summary>The one reader of a stored row's kind, level and number.</summary>
        public static PermissionScope FromStored(PermissionScopeType kind, int? levelId, int? scopeId) => (kind, levelId, scopeId) switch
        {
            (PermissionScopeType.System, _, null) => TheOrganisation,
            (PermissionScopeType.AllUnits, _, null) => AllUnits,
            (PermissionScopeType.Team or PermissionScopeType.Portfolio, int level, int number) => On(new UnitId(LevelId.FromNumber(level), number)),
            _ => Unreadable,
        };

        /// <summary>The kind, level and number a row stores: a unit's kind by leaf or upper unit, with the unit's own level.</summary>
        public abstract (PermissionScopeType Kind, int? Level, int? Number) ToStored();

        public sealed record Organisation : PermissionScope
        {
            public override (PermissionScopeType Kind, int? Level, int? Number) ToStored() => (PermissionScopeType.System, null, null);
        }

        public sealed record EveryUnit : PermissionScope
        {
            public override (PermissionScopeType Kind, int? Level, int? Number) ToStored() => (PermissionScopeType.AllUnits, null, null);
        }

        public sealed record OnUnit(UnitId Unit) : PermissionScope
        {
            public override (PermissionScopeType Kind, int? Level, int? Number) ToStored()
                => (StoredUnitKind.PermissionScopeTypeOf(Unit), Unit.Level.ToNumber(), Unit.Number);
        }

        public sealed record NamesNothing : PermissionScope
        {
            public override (PermissionScopeType Kind, int? Level, int? Number) ToStored()
                => throw new InvalidOperationException("An Unreadable scope names nothing and is never written. Read the row's kind, level and number again, or remove the row.");

            public override string ToString() => "Unreadable";
        }
    }
}
