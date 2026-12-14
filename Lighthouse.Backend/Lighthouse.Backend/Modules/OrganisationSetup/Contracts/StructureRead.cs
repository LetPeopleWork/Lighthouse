using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public abstract record StructureRead
    {
        private StructureRead()
        {
        }

        /// <summary>The level on the place right above the leaf units, or none while the leaf level is the only one.</summary>
        public abstract LevelId? LevelRightAboveTheLeafUnits { get; }

        /// <remarks>Before the levels are built there are two levels at most, so the level above the leaf units sits right above them.</remarks>
        public sealed record NotMigrated : StructureRead
        {
            public override LevelId? LevelRightAboveTheLeafUnits => LevelId.Portfolio;
        }

        public sealed record Migrated(OrganisationStructureView Structure) : StructureRead
        {
            public override LevelId? LevelRightAboveTheLeafUnits => Structure.Levels.FirstOrDefault(level => level.Position.IsRightAboveTheLeaf)?.Level;
        }
    }
}
