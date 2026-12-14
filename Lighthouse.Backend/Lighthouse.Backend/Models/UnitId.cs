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
            { IsUpper: true } => LevelRole.FeatureLevel,
            _ => throw new InvalidOperationException($"The unit {Number} names the level '{Level}', but levels are numbered from {LevelId.Team.ToNumber()}. Name the unit by a level the organization holds."),
        };

        /// <summary>Whether the unit sits on any level above the leaf units.</summary>
        public bool IsUpper => Level.ToNumber() > LevelId.Team.ToNumber();

        public static UnitId Of(Unit unit) => new(LevelId.Of(unit), unit.Id);

        public static UnitId ForTeam(int number) => new(LevelId.Team, number);

        public static UnitId ForPortfolio(int number) => new(LevelId.Portfolio, number);
    }
}
