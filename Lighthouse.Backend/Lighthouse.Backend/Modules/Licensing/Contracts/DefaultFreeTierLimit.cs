using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Licensing.Contracts
{
    /// <summary>How many units a free licence holds on a level when no route counts against a different limit.</summary>
    public readonly record struct DefaultFreeTierLimit(LevelRole Level, int Limit)
    {
        private const int LeafLimit = 3;

        private const int FeatureLevelLimit = 1;

        public static DefaultFreeTierLimit Of(LevelRole level) => level switch
        {
            LevelRole.Leaf => new DefaultFreeTierLimit(level, LeafLimit),
            LevelRole.FeatureLevel => new DefaultFreeTierLimit(level, FeatureLevelLimit),
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, $"The level role {level} has no free-tier limit. Ask for {LevelRole.Leaf} or {LevelRole.FeatureLevel}."),
        };
    }
}
