using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <summary>An item type a unit stopped reading because its connection no longer maps it to the unit's level.</summary>
    public sealed class UnitTypeLossNotice
    {
        public int Id { get; set; }

        private string storedKind = string.Empty;

        public string StoredKind
        {
            get => storedKind;
            set
            {
                storedKind = value;
                LevelId = value switch { "Team" => 1, "Portfolio" => 2, _ => null };
            }
        }

        /// <summary>The number of the level of the unit, empty when the stored kind names no level. It follows the stored kind and is set nowhere else.</summary>
        public int? LevelId { get; private set; }

        public int UnitNumber { get; set; }

        public string LostType { get; set; } = string.Empty;

        public DateTime RecordedAt { get; set; }
    }
}
