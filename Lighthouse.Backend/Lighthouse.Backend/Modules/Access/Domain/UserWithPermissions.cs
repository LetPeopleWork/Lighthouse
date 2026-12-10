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
        private IReadOnlyList<UserPermission> SystemAdminRows =>
            [.. rows.Where(row => row is { ScopeType: PermissionScopeType.System, Role: UserRole.SystemAdmin })];

        public PermissionRowChange GiveSystemAdmin(DateTime grantedAt)
        {
            return new PermissionRowChange(
                AddedUnlessHeld(SystemAdminRows, new PermissionRule(PermissionScopeType.System, null, UserRole.SystemAdmin), grantedAt),
                []);
        }

        public PermissionRowChange TakeSystemAdmin()
        {
            return new PermissionRowChange([], SystemAdminRows);
        }

        public PermissionRowChange SetRoleOn(UnitId unit, UserRole role, DateTime grantedAt)
        {
            var held = RowsThatFit(unit).ToLookup(row => row.Role == role);
            return new PermissionRowChange(
                AddedUnlessHeld(held[true], new PermissionRule(StoredUnitKind.PermissionScopeTypeOf(unit), unit.Number, role), grantedAt),
                [.. held[false]]);
        }

        public PermissionRowChange Leave(UnitId unit)
        {
            return new PermissionRowChange([], [.. RowsThatFit(unit)]);
        }

        private IEnumerable<UserPermission> RowsThatFit(UnitId unit)
        {
            var scopeType = StoredUnitKind.PermissionScopeTypeOf(unit);
            return rows.Where(row => row.ScopeType == scopeType
                && row.ScopeId == unit.Number
                && RoleInScope.TryForMember(unit, row.Role, out _));
        }

        private IReadOnlyList<UserPermission> AddedUnlessHeld(IEnumerable<UserPermission> held, PermissionRule wanted, DateTime grantedAt)
        {
            if (held.Any())
            {
                return [];
            }

            return
            [
                new UserPermission
                {
                    UserProfileId = userId,
                    ScopeType = wanted.ScopeType,
                    ScopeId = wanted.ScopeId,
                    Role = wanted.Role,
                    GrantedAt = grantedAt,
                },
            ];
        }
    }
}
