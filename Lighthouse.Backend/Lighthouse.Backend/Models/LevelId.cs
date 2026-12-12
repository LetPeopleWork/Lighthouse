using System.Globalization;

namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// A level is named by its number, given once: 1 is the Team level, 2 the level above. A number no level has is
    /// still a level id, so every lookup by it answers not found, as it does for any level nobody created.
    /// </summary>
    public readonly record struct LevelId(int Id)
    {
        public static LevelId Team { get; } = new(1);

        public static LevelId Portfolio { get; } = new(2);

        /// <summary>Teams sit on the level where the work is done, Portfolios on the one above it.</summary>
        public static LevelId Of(Unit unit) => unit is Team ? Team : Portfolio;

        public static LevelId FromNumber(int number) => new(number);

        /// <summary>The number the level is addressed by: 1 for the Team level, 2 for the level above.</summary>
        public int ToNumber() => Id;

        // The Team and Portfolio levels keep the words they were named by before they had a number, so every text a
        // reader sees names them as it did; a level without such a word is named by its number.
        public override string ToString() => Id switch
        {
            1 => "Team",
            2 => "Portfolio",
            _ => Id.ToString(CultureInfo.InvariantCulture),
        };
    }
}
