namespace Lighthouse.Backend.Models.Authorization
{
    /// <summary>A stored row that holds a role on a scope, named by kind, level and number.</summary>
    public interface IScopedRow
    {
        PermissionScopeType ScopeType { get; }

        int? LevelId { get; }

        int? ScopeId { get; }
    }
}
