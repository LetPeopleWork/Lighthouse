using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Licensing.Contracts
{
    /// <summary>How many units a free licence holds on a level when no route counts against a different limit.</summary>
    public readonly record struct DefaultFreeTierLimit(LevelRole Level, int Limit)
    {
        private const int LeafLimit = 3;

        private const int FeatureLevelLimit = 1;

        /// <summary>
        /// Whether a level at this place, holding this many units, is within the free tier: the leaf level keeps its units,
        /// the level right above the Teams keeps one, and a level higher up keeps none because its units are frozen.
        /// </summary>
        public static bool Allows(LevelPosition position, int unitCountOnLevel)
        {
            ArgumentNullException.ThrowIfNull(position);

            if (position.IsLeaf)
            {
                return unitCountOnLevel <= Of(LevelRole.Leaf).Limit;
            }

            return position.IsRightAboveTheLeaf && unitCountOnLevel <= Of(LevelRole.FeatureLevel).Limit;
        }

        public static DefaultFreeTierLimit Of(LevelRole level) => level switch
        {
            LevelRole.Leaf => new DefaultFreeTierLimit(level, LeafLimit),
            LevelRole.FeatureLevel => new DefaultFreeTierLimit(level, FeatureLevelLimit),
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, $"The level role {level} has no free-tier limit. Ask for {LevelRole.Leaf} or {LevelRole.FeatureLevel}."),
        };
    }
}
