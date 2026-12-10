using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>The stored rows that come and go when a person is given or loses a role. Either may be empty.</summary>
    public sealed record PermissionRowChange(IReadOnlyList<UserPermission> RowsToAdd, IReadOnlyList<UserPermission> RowsToRemove);
}
