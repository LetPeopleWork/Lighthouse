using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// What one person may do: their System role, kept apart, and their role on each unit, which is the higher of the
    /// role they hold on that unit and the role of every SSO group rule that reaches it, and Viewer on every unit while
    /// everyone signed in can view. On a unit only Viewer and Admin give anything, and Admin on all never reads as the
    /// System role. A rule only adds. The unit roles are worked out on the first unit question, so asking for the System
    /// role never depends on them, nor on the switch.
    /// </summary>
    public sealed class EffectiveAccess
    {
        private static readonly PermissionRule EveryoneSignedInViewer = new(PermissionScope.AllUnits, UserRole.Viewer);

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
                .Where(row => row.Scope == PermissionScope.TheOrganisation)
                .Aggregate((UserRole?)null, (highest, row) => Higher(highest, row.Role));

            return new EffectiveAccess(
                systemRole,
                new Lazy<UnitRoles>(() => UnitRoles.From(owned, WithEveryoneSignedIn(ruleRows, everyoneSignedInCanView))));
        }

        public bool IsSystemAdmin => systemRole == UserRole.SystemAdmin;

        public bool AdministersAnyUnit => unitRoles.Value.AdministersAny;

        public bool CanRead(UnitId unit)
        {
            return RoleOn(unit) is UserRole.Viewer or UserRole.UnitAdmin;
        }

        public bool CanWrite(UnitId unit)
        {
            return RoleOn(unit) == UserRole.UnitAdmin;
        }

        /// <param name="storedUnits">
        /// Every stored unit with its level, since a rule names no unit and so cannot list the units it administers.
        /// </param>
        public IReadOnlyList<UnitId> AdministeredUnits(IEnumerable<UnitId> storedUnits)
        {
            return [.. storedUnits.Where(CanWrite)];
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

            if (keyRow.Scope is not PermissionScope.OnUnit { Unit: var unit })
            {
                return false;
            }

            var ownerGives = RoleOn(unit) is { } ownerRole ? PriorityOnAUnit(ownerRole) : 0;
            return ownerGives > 0 && ownerGives >= PriorityOnAUnit(keyRow.Role);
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

        private static UserRole Higher(UserRole? current, UserRole candidate)
        {
            return current is null || Priority(candidate) > Priority(current.Value) ? candidate : current.Value;
        }

        private static int Priority(UserRole role)
        {
            return role switch
            {
                UserRole.SystemAdmin => 4,
                UserRole.UnitAdmin => 3,
                UserRole.Viewer => 2,
                _ => 0,
            };
        }

        // On a unit only Viewer and Admin give anything; any other role, such as an old admin role of the other kind of
        // unit, gives nothing there.
        private static int PriorityOnAUnit(UserRole role)
        {
            return role is UserRole.Viewer or UserRole.UnitAdmin ? Priority(role) : 0;
        }

        private sealed class UnitRoles
        {
            private readonly Dictionary<UnitId, UserRole> heldOnUnits;
            private readonly List<UserRole> reachingEveryUnit;

            private UnitRoles(Dictionary<UnitId, UserRole> heldOnUnits, List<UserRole> reachingEveryUnit)
            {
                this.heldOnUnits = heldOnUnits;
                this.reachingEveryUnit = reachingEveryUnit;
            }

            public static UnitRoles From(IEnumerable<PermissionRule> ownerRows, IEnumerable<PermissionRule> ruleRows)
            {
                var heldOnUnits = new Dictionary<UnitId, UserRole>();
                foreach (var row in ownerRows)
                {
                    if (row.Scope is PermissionScope.OnUnit { Unit: var unit })
                    {
                        heldOnUnits[unit] = HigherOnAUnit(heldOnUnits.TryGetValue(unit, out var existing) ? existing : null, row.Role);
                    }
                }

                var reachingEveryUnit = ruleRows
                    .Where(row => AppliesTo.TryFrom(row, out _))
                    .Select(row => row.Role)
                    .ToList();

                return new UnitRoles(heldOnUnits, reachingEveryUnit);
            }

            public bool AdministersAny => heldOnUnits.Values.Concat(reachingEveryUnit).Any(role => role == UserRole.UnitAdmin);

            public UserRole? RoleOn(UnitId unit)
            {
                UserRole? held = heldOnUnits.TryGetValue(unit, out var role) ? role : null;
                return reachingEveryUnit.Aggregate(held, (highest, given) => HigherOnAUnit(highest, given));
            }

            private static UserRole HigherOnAUnit(UserRole? current, UserRole candidate)
            {
                return current is null || PriorityOnAUnit(candidate) > PriorityOnAUnit(current.Value) ? candidate : current.Value;
            }
        }
    }
}
