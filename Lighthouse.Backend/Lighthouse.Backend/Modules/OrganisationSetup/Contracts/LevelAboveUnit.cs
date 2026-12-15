using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>The level on the next place up from an upper unit's own level, or why there is none.</summary>
    public abstract record LevelAboveUnit
    {
        private LevelAboveUnit()
        {
        }

        /// <summary>No unit of this number is held.</summary>
        public sealed record UnitNotFound : LevelAboveUnit;

        /// <summary>The unit sits on the top level.</summary>
        public sealed record NoLevelAbove : LevelAboveUnit;

        public sealed record Level(LevelId Id) : LevelAboveUnit;
    }
}
