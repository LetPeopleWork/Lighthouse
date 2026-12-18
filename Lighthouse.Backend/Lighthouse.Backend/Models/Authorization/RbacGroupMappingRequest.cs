namespace Lighthouse.Backend.Models.Authorization
{
    public class RbacGroupMappingRequest
    {
        public string GroupValue { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public string ScopeType { get; set; } = string.Empty;

        /// <summary>The number of the level of the unit the rule names; empty for the organisation. An older client sends none.</summary>
        public int? Level { get; set; }

        public int? ScopeId { get; set; }
    }
}
