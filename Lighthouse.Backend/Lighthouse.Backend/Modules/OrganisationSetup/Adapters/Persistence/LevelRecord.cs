namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public class LevelRecord
    {
        /// <summary>The level id: 1 for the Team level, 2 for the level above.</summary>
        public int Key { get; set; }

        public int OrganisationStructureId { get; set; }

        public int Ordinal { get; set; }

        public string UnitSingular { get; set; } = string.Empty;

        public string UnitPlural { get; set; } = string.Empty;

        public string ItemSingular { get; set; } = string.Empty;

        public string ItemPlural { get; set; } = string.Empty;

        /// <summary>Null until the start-up step gives the level its value.</summary>
        public int? FreshnessMinutes { get; set; }
    }
}
