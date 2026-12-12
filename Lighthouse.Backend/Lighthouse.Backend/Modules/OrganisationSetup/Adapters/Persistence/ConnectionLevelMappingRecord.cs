namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public class ConnectionLevelMappingRecord
    {
        public int ConnectionId { get; set; }

        /// <summary>The level id: 1 for the Team level, 2 for the level above.</summary>
        public int LevelKey { get; set; }

        /// <summary>In the mapping's spelling and order.</summary>
        public List<string> ItemTypes { get; set; } = [];

        /// <summary>How the list was written, as the name of a MappingOrigin.</summary>
        public string Origin { get; set; } = string.Empty;

        // Two saves widening the same level would otherwise each write their own list and lose the other's type.
        public Guid ConcurrencyToken { get; set; }
    }
}
