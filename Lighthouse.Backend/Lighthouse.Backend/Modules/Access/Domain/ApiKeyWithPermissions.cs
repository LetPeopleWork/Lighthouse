using System.Diagnostics.CodeAnalysis;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// One API key with every row that limits it, as stored or as asked for. A key with no rows acts with everything its
    /// owner may do, so every row stays, also one that gives nothing: dropping the last one would make the key a full one.
    /// </summary>
    public sealed class ApiKeyWithPermissions(IEnumerable<PermissionRule> rows)
    {
        private readonly List<PermissionRule> rows = [.. rows];

        public bool IsLimited => rows.Count > 0;

        public static bool CanBeNamed([NotNullWhen(true)] string? name, [NotNullWhen(false)] out string? refusal)
        {
            refusal = string.IsNullOrWhiteSpace(name) ? "API key name is required." : null;
            return refusal is null;
        }

        public EffectiveAccess AccessOutOf(EffectiveAccess ownerAccess)
        {
            return IsLimited ? ownerAccess.LimitedTo(rows) : ownerAccess;
        }

        public IReadOnlyList<ApiKeyPermission> RowsToStore(DateTime grantedAt)
        {
            return
            [
                .. rows.Select(row =>
                {
                    var stored = new ApiKeyPermission { Role = StoredRole.Write(row.Role, row.Scope), GrantedAt = grantedAt };
                    stored.PlaceOn(row.Scope);
                    return stored;
                }),
            ];
        }
    }
}
