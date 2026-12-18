namespace Lighthouse.Backend.Models.Authorization
{
    public class RbacGroupMappingSummary
    {
        public int Id { get; set; }

        public string GroupValue { get; set; } = string.Empty;

        public UserRole Role { get; set; }

        /// <summary>Team for a leaf unit and Portfolio for an upper unit of any level; read Level for which level.</summary>
        public PermissionScopeType ScopeType { get; set; }

        /// <summary>The number of the level of the unit the rule names; empty for the organisation and for all units.</summary>
        public int? Level { get; set; }

        public int? ScopeId { get; set; }

        /// <summary>A stored rule as an answer: an admin rule on a unit reads as Admin, whatever kind of admin was stored.</summary>
        public static RbacGroupMappingSummary Of(RbacGroupMapping mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            return new RbacGroupMappingSummary
            {
                Id = mapping.Id,
                GroupValue = mapping.GroupValue,
                Role = mapping.ReadRule().Role,
                ScopeType = mapping.ScopeType,
                Level = mapping.LevelId,
                ScopeId = mapping.ScopeId,
            };
        }
    }
}
