namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// One item the upgrade gave to another upper unit, as the upgrade found it: written once by the migration that gave
    /// every item one holder, never afterwards. The names are copies, so renaming or deleting a unit or Delivery later
    /// changes no line.
    /// </summary>
    public class ItemMovedAtUpgradeRecord
    {
        public int Id { get; set; }

        public int ItemId { get; set; }

        public string ItemReferenceId { get; set; } = string.Empty;

        public string ItemName { get; set; } = string.Empty;

        public int LostByUnitId { get; set; }

        public string LostByName { get; set; } = string.Empty;

        public int HolderUnitId { get; set; }

        public string HolderName { get; set; } = string.Empty;

        /// <summary>An active Delivery of the losing unit the item left, or none when it was in none.</summary>
        public int? LeftDeliveryId { get; set; }

        public string? LeftDeliveryName { get; set; }
    }
}
