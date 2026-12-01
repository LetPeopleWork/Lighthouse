namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public class UpgradeNoteDismissalRecord
    {
        public int Id { get; set; }

        public int ConnectionId { get; set; }

        /// <summary>In the mapping's spelling.</summary>
        public string Type { get; set; } = string.Empty;

        // The unique index compares this upper-cased copy, so a pair dismissed as Epic and as EPIC is stored once.
        public string NormalizedType { get; set; } = string.Empty;

        public DateTime DismissedAt { get; set; }
    }
}
