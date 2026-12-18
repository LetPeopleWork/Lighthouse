using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// One person with every row they hold, which says what changes when they are given or lose a role. A row whose role
    /// does not fit its unit gives nothing there and is left alone.
    /// </summary>
    public sealed class UserWithPermissions(int userId, IReadOnlyCollection<UserPermission> rows)
    {
        // A System Admin row with a unit number counts as held, although it grants nothing.
        private IEnumerable<UserPermission> SystemAdminRows =>
            rows.Where(row => row is { ScopeType: PermissionScopeType.System, Role: UserRole.SystemAdmin });

        private static PermissionRule TheSystemAdminRole => new(PermissionScope.TheOrganisation, UserRole.SystemAdmin);

        public PermissionRowChange GiveSystemAdmin(DateTime grantedAt)
        {
            return new PermissionRowChange(
                AddedUnlessHeld(SystemAdminRows, TheSystemAdminRole, grantedAt),
                []);
        }

        public PermissionRowChange TakeSystemAdmin()
        {
            return new PermissionRowChange([], [.. SystemAdminRows]);
        }

        public PermissionRowChange SetRoleOn(UnitId unit, UserRole role, DateTime grantedAt)
        {
            var held = RowsThatFit(unit).ToLookup(row => row.ReadRule().Role == role);
            return new PermissionRowChange(
                AddedUnlessHeld(held[true], new PermissionRule(PermissionScope.On(unit), role), grantedAt),
                [.. held[false]]);
        }

        public PermissionRowChange Leave(UnitId unit)
        {
            return new PermissionRowChange([], [.. RowsThatFit(unit)]);
        }

        private IEnumerable<UserPermission> RowsThatFit(UnitId unit)
        {
            var onTheUnit = PermissionScope.On(unit);
            return rows.Where(row => row.ReadRule() is var rule
                && rule.Scope == onTheUnit
                && RoleInScope.TryForMember(unit, rule.Role, out _));
        }

        private IReadOnlyList<UserPermission> AddedUnlessHeld(IEnumerable<UserPermission> held, PermissionRule wanted, DateTime grantedAt)
        {
            if (held.Any())
            {
                return [];
            }

            var added = new UserPermission
            {
                UserProfileId = userId,
                Role = StoredRole.Write(wanted.Role, wanted.Scope),
                GrantedAt = grantedAt,
            };
            added.PlaceOn(wanted.Scope);
            return [added];
        }
    }
}
