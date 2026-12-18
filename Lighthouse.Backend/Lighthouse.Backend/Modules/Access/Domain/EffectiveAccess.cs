using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// What one person may do: their System role, kept apart, and their role on each Team and Portfolio, which is the
    /// higher of the role they hold on that unit and the role of every SSO group rule that reaches it, and Viewer on
    /// every unit while everyone signed in can view. Admin on all reads as Team Admin on a Team and Portfolio Admin on
    /// a Portfolio, and never as the System role. A rule only adds. The unit roles are worked out on the first unit
    /// question, so asking for the System role never depends on them, nor on the switch.
    /// </summary>
    public sealed class EffectiveAccess
    {
        private static readonly PermissionRule EveryoneSignedInViewer = new(PermissionScopeType.AllUnits, null, UserRole.Viewer);

        private readonly UserRole? systemRole;
        private readonly Lazy<UnitRoles> unitRoles;

        private EffectiveAccess(UserRole? systemRole, Lazy<UnitRoles> unitRoles)
        {
            this.systemRole = systemRole;
            this.unitRoles = unitRoles;
        }

        /// <param name="ownerRows">The rows the person holds, on the System or on one unit each.</param>
        /// <param name="ruleRows">The rows of the person's SSO groups that apply to a set of units rather than to one.</param>
        public static EffectiveAccess Resolve(IEnumerable<PermissionRule> ownerRows, IEnumerable<PermissionRule> ruleRows)
        {
            return Resolve(ownerRows, ruleRows, static () => false);
        }

        /// <param name="ownerRows">The rows the person holds, on the System or on one unit each.</param>
        /// <param name="ruleRows">The rows of the person's SSO groups that apply to a set of units rather than to one.</param>
        /// <param name="everyoneSignedInCanView">
        /// Asks whether everyone signed in can view, for a person whose profile is resolved. It is asked only with the
        /// first unit question, so a switch that cannot be read fails that question and leaves the System role alone.
        /// </param>
        public static EffectiveAccess Resolve(
            IEnumerable<PermissionRule> ownerRows,
            IEnumerable<PermissionRule> ruleRows,
            Func<bool> everyoneSignedInCanView)
        {
            var owned = ownerRows.ToList();
            var systemRole = owned
                .Where(row => row is { ScopeType: PermissionScopeType.System, ScopeId: null })
                .Aggregate((UserRole?)null, (highest, row) => Higher(highest, row.Role));

            return new EffectiveAccess(
                systemRole,
                new Lazy<UnitRoles>(() => UnitRoles.From(owned, WithEveryoneSignedIn(ruleRows, everyoneSignedInCanView))));
        }

        public bool IsSystemAdmin => systemRole == UserRole.SystemAdmin;

        public bool AdministersAnyUnit => unitRoles.Value.AdministersAny;

        public bool CanRead(UnitId unit)
        {
            var role = RoleOn(unit);
            return role == UserRole.Viewer || (role is not null && role == AdminRoleOn(unit));
        }

        public bool CanWrite(UnitId unit)
        {
            var role = RoleOn(unit);
            return role is not null && role == AdminRoleOn(unit);
        }

        /// <param name="storedUnits">
        /// Every stored unit with its level, since a rule names no unit and a stored role names an upper unit by its
        /// number alone, so neither can list the units it administers.
        /// </param>
        public IReadOnlyList<UnitId> AdministeredUnits(IEnumerable<UnitId> storedUnits)
        {
            var stored = storedUnits.ToList();
            var storedHeld = stored.Select(HeldUnit.Of).ToHashSet();
            var heldElsewhere = unitRoles.Value.HeldUnits.Where(held => !storedHeld.Contains(held)).Select(held => held.Unit);
            return [.. stored.Concat(heldElsewhere).Where(CanWrite)];
        }

        /// <summary>
        /// The access of an API key limited to these rows: each row the owner covers on that unit, at the key's own
        /// scope. The key never takes over the owner's rules, so it reaches nothing beyond its own rows.
        /// </summary>
        public EffectiveAccess LimitedTo(IEnumerable<PermissionRule> keyRows)
        {
            return Resolve(keyRows.Where(Covers), []);
        }

        private bool Covers(PermissionRule keyRow)
        {
            if (IsSystemAdmin)
            {
                return true;
            }

            if (!TryUnitOf(keyRow, out var unit))
            {
                return false;
            }

            var ownerGives = RoleOn(unit) is { } ownerRole ? PriorityOn(unit, ownerRole) : 0;
            return ownerGives > 0 && ownerGives >= PriorityOn(unit, keyRow.Role);
        }

        private UserRole? RoleOn(UnitId unit)
        {
            return unitRoles.Value.RoleOn(unit);
        }

        // The switch can only give reading, so it joins the rules as one Viewer reach on all units.
        private static IEnumerable<PermissionRule> WithEveryoneSignedIn(IEnumerable<PermissionRule> ruleRows, Func<bool> everyoneSignedInCanView)
        {
            return everyoneSignedInCanView() ? ruleRows.Append(EveryoneSignedInViewer) : ruleRows;
        }

        private static UserRole AdminRoleOn(UnitId unit)
        {
            return unit.Role == LevelRole.Leaf ? UserRole.TeamAdmin : UserRole.PortfolioAdmin;
        }

        private static UserRole Higher(UserRole? current, UserRole candidate)
        {
            return current is null || Priority(candidate) > Priority(current.Value) ? candidate : current.Value;
        }

        private static int Priority(UserRole role)
        {
            return role switch
            {
                UserRole.SystemAdmin => 4,
                UserRole.TeamAdmin => 3,
                UserRole.PortfolioAdmin => 3,
                UserRole.Viewer => 2,
                _ => 0,
            };
        }

        // On a unit, only Viewer and the admin role of that kind of unit give anything there.
        private static int PriorityOn(UnitId unit, UserRole role)
        {
            return role == UserRole.Viewer || role == AdminRoleOn(unit) ? Priority(role) : 0;
        }

        // A row on the System or on all units names no unit; only a Team or Portfolio row with a number does.
        private static bool TryUnitOf(PermissionRule row, out UnitId unit)
        {
            unit = default;
            if (row.ScopeType is not (PermissionScopeType.Team or PermissionScopeType.Portfolio) || row.ScopeId is not { } unitId)
            {
                return false;
            }

            unit = StoredUnitKind.UnitOf(row.ScopeType, unitId);
            return true;
        }

        private sealed record Reach(AppliesTo AppliesTo, UserRole Role)
        {
            public bool Administers => AdministersOn(UnitId.ForTeam(0)) || AdministersOn(UnitId.ForPortfolio(0));

            public UserRole? GivesOn(UnitId unit)
            {
                if (!AppliesTo.Reaches(unit))
                {
                    return null;
                }

                return Role == UserRole.UnitAdmin ? AdminRoleOn(unit) : Role;
            }

            private bool AdministersOn(UnitId unit)
            {
                return GivesOn(unit) is { } given && given == AdminRoleOn(unit);
            }
        }

        /// <summary>
        /// A unit as a stored role names it: a leaf unit, or an upper unit by its number alone. Upper units of every level
        /// share one number counter, so the number names exactly one upper unit, whatever its level.
        /// </summary>
        private readonly record struct HeldUnit(bool IsUpper, int Number)
        {
            public UserRole AdminRole => IsUpper ? UserRole.PortfolioAdmin : UserRole.TeamAdmin;

            public static HeldUnit Of(UnitId unit) => new(unit.IsUpper, unit.Number);

            /// <summary>A unit the stored role names but no stored unit matches is named on the level its stored kind stands for.</summary>
            public UnitId Unit => IsUpper ? UnitId.ForPortfolio(Number) : UnitId.ForTeam(Number);
        }

        private sealed class UnitRoles
        {
            private readonly Dictionary<HeldUnit, UserRole> heldOnUnits;
            private readonly List<Reach> reaches;

            private UnitRoles(Dictionary<HeldUnit, UserRole> heldOnUnits, List<Reach> reaches)
            {
                this.heldOnUnits = heldOnUnits;
                this.reaches = reaches;
            }

            public static UnitRoles From(IEnumerable<PermissionRule> ownerRows, IEnumerable<PermissionRule> ruleRows)
            {
                var heldOnUnits = new Dictionary<HeldUnit, UserRole>();
                foreach (var row in ownerRows)
                {
                    if (TryUnitOf(row, out var unit))
                    {
                        var held = HeldUnit.Of(unit);
                        heldOnUnits[held] = HigherOn(unit, heldOnUnits.TryGetValue(held, out var existing) ? existing : null, row.Role);
                    }
                }

                var reaches = new List<Reach>();
                foreach (var row in ruleRows)
                {
                    if (AppliesTo.TryFrom(row, out var appliesTo))
                    {
                        reaches.Add(new Reach(appliesTo, row.Role));
                    }
                }

                return new UnitRoles(heldOnUnits, reaches);
            }

            public bool AdministersAny => heldOnUnits.Any(entry => entry.Value == entry.Key.AdminRole)
                || reaches.Any(reach => reach.Administers);

            public IEnumerable<HeldUnit> HeldUnits => heldOnUnits.Keys;

            public UserRole? RoleOn(UnitId unit)
            {
                UserRole? held = heldOnUnits.TryGetValue(HeldUnit.Of(unit), out var role) ? role : null;
                return reaches
                    .Select(reach => reach.GivesOn(unit))
                    .OfType<UserRole>()
                    .Aggregate(held, (highest, given) => HigherOn(unit, highest, given));
            }

            // On a unit, a role that does not belong to that unit type, such as Portfolio Admin on a Team, gives
            // nothing there, so it must not hide a Viewer rule that reaches the unit.
            private static UserRole HigherOn(UnitId unit, UserRole? current, UserRole candidate)
            {
                return current is null || PriorityOn(unit, candidate) > PriorityOn(unit, current.Value) ? candidate : current.Value;
            }
        }
    }
}
