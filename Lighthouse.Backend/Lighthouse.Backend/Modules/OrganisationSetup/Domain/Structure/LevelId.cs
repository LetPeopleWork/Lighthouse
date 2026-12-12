using System.Globalization;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public readonly record struct LevelId(string Key)
    {
        public static LevelId Team { get; } = new("Team");

        public static LevelId Portfolio { get; } = new("Portfolio");

        /// <summary>Teams sit on the level where the work is done, Portfolios on the one above it.</summary>
        public static LevelId Of(WorkTrackingSystemOptionsOwner unit) => unit is Models.Team ? Team : Portfolio;

        /// <summary>
        /// The level a number names: 1 is the Team level, 2 the level above. Any other number gives a key that no level
        /// holds, so every path that looks a level up by its key answers not found, as it does for a key nobody has.
        /// </summary>
        public static LevelId FromNumber(int number) => new(LevelKeyOf(number));

        private static string LevelKeyOf(int number) => number switch
        {
            1 => Team.Key,
            2 => Portfolio.Key,
            _ => number.ToString(CultureInfo.InvariantCulture),
        };

        /// <summary>The number the level is addressed by: 1 for the Team level, 2 for the level above.</summary>
        public int ToNumber() => UnitId.LevelNumberOf(Key) ?? throw new InvalidOperationException($"The level key '{Key}' has no number, because only '{Team.Key}' and '{Portfolio.Key}' name a level. Name the level with LevelId.Team, LevelId.Portfolio or LevelId.FromNumber.");
    }
}
