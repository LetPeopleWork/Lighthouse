using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public sealed record LevelView(LevelId Level, int Ordinal, string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural)
    {
        /// <summary>How many units the level holds; a level is removed only while it holds none.</summary>
        public int UnitCount { get; init; }

        public LevelPosition Position => LevelPosition.At(Ordinal);
    }
}
