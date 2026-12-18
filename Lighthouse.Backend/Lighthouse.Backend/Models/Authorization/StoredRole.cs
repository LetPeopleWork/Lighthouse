namespace Lighthouse.Backend.Models.Authorization
{
    /// <summary>
    /// How a role on a unit is stored. Admin of a unit is stored as the value the release before reads, Team Admin on a
    /// leaf unit and Portfolio Admin on an upper unit, and that value reads back as Admin of the unit. An old admin role
    /// of the other kind of unit, or on a scope that is not a unit, reads as itself and grants nothing, as before.
    /// </summary>
    public static class StoredRole
    {
        public static UserRole Read(UserRole stored, PermissionScope scope)
            => scope is PermissionScope.OnUnit onUnit && stored == OldAdminRoleOn(onUnit.Unit) ? UserRole.UnitAdmin : stored;

        public static UserRole Write(UserRole role, PermissionScope scope)
            => scope is PermissionScope.OnUnit onUnit && role == UserRole.UnitAdmin ? OldAdminRoleOn(onUnit.Unit) : role;

        private static UserRole OldAdminRoleOn(UnitId unit) => unit.IsUpper ? UserRole.PortfolioAdmin : UserRole.TeamAdmin;
    }
}
