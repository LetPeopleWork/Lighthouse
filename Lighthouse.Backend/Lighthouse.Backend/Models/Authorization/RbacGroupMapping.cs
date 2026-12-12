namespace Lighthouse.Backend.Models.Authorization
{
    public class RbacGroupMapping : IConcurrencyTokenEntity
    {
        public int Id { get; set; }

        public Guid ConcurrencyToken { get; set; }

        public string GroupValue { get; set; } = string.Empty;

        public UserRole Role { get; set; }

        private PermissionScopeType scopeType;

        public PermissionScopeType ScopeType
        {
            get => scopeType;
            set
            {
                scopeType = value;
                LevelId = StoredUnitKind.LevelNumberOf(value);
            }
        }

        /// <summary>The number of the level the scope names, empty for the whole system and for all units. It follows the scope type and is set nowhere else.</summary>
        public int? LevelId { get; private set; }

        public int? ScopeId { get; set; }
    }
}
