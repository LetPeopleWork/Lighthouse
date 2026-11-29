namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <summary>An item type a unit stopped reading because its connection no longer maps it to the unit's level.</summary>
    public sealed class UnitTypeLossNotice
    {
        public int Id { get; set; }

        public string StoredKind { get; set; } = string.Empty;

        public int UnitNumber { get; set; }

        public string LostType { get; set; } = string.Empty;

        public DateTime RecordedAt { get; set; }
    }
}
