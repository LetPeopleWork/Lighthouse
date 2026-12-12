using System.Globalization;

namespace Lighthouse.Backend.Models
{
    /// <summary>A unit is named by the stored key of its level and its number on that level.</summary>
    public readonly record struct UnitId(string Level, int Number)
    {
        public const string TeamLevel = "Team";

        public const string PortfolioLevel = "Portfolio";

        public bool IsTeam => Level == TeamLevel;

        public bool IsPortfolio => Level == PortfolioLevel;

        public LevelRole Role => Level switch
        {
            TeamLevel => LevelRole.Leaf,
            PortfolioLevel => LevelRole.FeatureLevel,
            _ => throw new InvalidOperationException($"The unit {Number} names the level '{Level}', which is neither '{TeamLevel}' nor '{PortfolioLevel}'. Name the unit with UnitId.ForTeam or UnitId.ForPortfolio."),
        };

        /// <summary>The number of the unit's level: 1 for the Team level, 2 for the level above.</summary>
        public int? LevelNumber => LevelNumberOf(Level);

        /// <summary>The number a level key is addressed by, or nothing when no level has that key.</summary>
        public static int? LevelNumberOf(string levelKey) => levelKey switch
        {
            TeamLevel => 1,
            PortfolioLevel => 2,
            _ => null,
        };

        /// <summary>The key of the level a number names. A number no level holds gives a key that nothing looks up successfully.</summary>
        public static string LevelKeyOf(int levelNumber) => levelNumber switch
        {
            1 => TeamLevel,
            2 => PortfolioLevel,
            _ => levelNumber.ToString(CultureInfo.InvariantCulture),
        };

        public static UnitId ForTeam(int number) => new(TeamLevel, number);

        public static UnitId ForPortfolio(int number) => new(PortfolioLevel, number);
    }
}
