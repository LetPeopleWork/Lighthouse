using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Models
{
    /// <summary>A unit is named by its level and its number on that level.</summary>
    public readonly record struct UnitId(LevelId Level, int Number)
    {
        public bool IsTeam => Level == LevelId.Team;

        public bool IsPortfolio => Level == LevelId.Portfolio;

        public LevelRole Role => this switch
        {
            { IsTeam: true } => LevelRole.Leaf,
            { IsPortfolio: true } => LevelRole.FeatureLevel,
            _ => throw new InvalidOperationException($"The unit {Number} names the level '{Level}', which is neither '{LevelId.Team}' nor '{LevelId.Portfolio}'. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio."),
        };

        /// <summary>The number of the unit's level: 1 for the Team level, 2 for the level above.</summary>
        public int LevelNumber => Level.Id;

        public static UnitId ForTeam(int number) => new(LevelId.Team, number);

        public static UnitId ForPortfolio(int number) => new(LevelId.Portfolio, number);
    }
}
