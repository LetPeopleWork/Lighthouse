namespace Lighthouse.Backend.Models.Authorization
{
    /// <summary>A role on a scope, as every access decision reads it.</summary>
    public readonly record struct PermissionRule(PermissionScope Scope, UserRole Role)
    {
        public static PermissionRule SystemAdmin => new(PermissionScope.TheOrganisation, UserRole.SystemAdmin);

        /// <summary>Reads a stored row: its scope by kind, level and number, and its role as the scope reads it.</summary>
        public static PermissionRule FromStored(PermissionScopeType kind, int? levelId, int? scopeId, UserRole role)
        {
            var scope = PermissionScope.FromStored(kind, levelId, scopeId);
            return new PermissionRule(scope, StoredRole.Read(role, scope));
        }

        public bool HasSameScopeAs(PermissionRule other)
        {
            return Scope == other.Scope;
        }
    }
}
