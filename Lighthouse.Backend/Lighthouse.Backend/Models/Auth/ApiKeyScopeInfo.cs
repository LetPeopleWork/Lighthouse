using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Models.Auth
{
    // The answer's own scope entry. It always carries Level, while the request's ApiKeyScopeDto must leave Level
    // optional for clients that predate it; one shared schema cannot say both.
    public class ApiKeyScopeInfo
    {
        public UserRole Role { get; set; }

        /// <summary>Team for a leaf unit and Portfolio for an upper unit of any level; Level says which level.</summary>
        public PermissionScopeType ScopeType { get; set; }

        /// <summary>The number of the level of the unit the entry names; empty for the organisation.</summary>
        public int? Level { get; set; }

        public int? ScopeId { get; set; }

        public PermissionRule ReadRule() => PermissionRule.FromStored(ScopeType, Level, ScopeId, Role);
    }
}
