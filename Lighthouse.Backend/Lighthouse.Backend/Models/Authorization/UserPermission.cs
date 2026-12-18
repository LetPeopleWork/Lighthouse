namespace Lighthouse.Backend.Models.Authorization
{
    public class UserPermission : IEntity, IScopedRow
    {
        public int Id { get; set; }

        public int UserProfileId { get; set; }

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

        /// <summary>
        /// The number of the level the scope names, empty for the whole system and for all units. Setting only the kind
        /// gives the kind's own level; <see cref="PlaceOn"/> writes a unit's own level, which is how every writer places a row.
        /// </summary>
        public int? LevelId { get; private set; }

        public int? ScopeId { get; set; }

        /// <summary>Places the row on a scope, writing its kind, level and number together.</summary>
        public void PlaceOn(PermissionScope scope)
        {
            ArgumentNullException.ThrowIfNull(scope);
            var (kind, level, number) = scope.ToStored();
            scopeType = kind;
            LevelId = level;
            ScopeId = number;
        }

        public PermissionRule ReadRule() => PermissionRule.FromStored(ScopeType, LevelId, ScopeId, Role);

        public int? GrantedByUserProfileId { get; set; }

        public DateTime GrantedAt { get; set; }
    }
}