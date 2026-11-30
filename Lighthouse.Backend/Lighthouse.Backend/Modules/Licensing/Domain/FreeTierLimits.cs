using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Licensing.Domain
{
    /// <summary>The free-tier limit of each level.</summary>
    public static class FreeTierLimits
    {
        private const int LeafLimit = 3;

        private const int FeatureLevelLimit = 1;

        public static int DefaultFor(LevelRole role) => role switch
        {
            LevelRole.Leaf => LeafLimit,
            LevelRole.FeatureLevel => FeatureLevelLimit,
            _ => throw UnknownLevel(role),
        };

        /// <param name="overrideLimit">The limit a route counts against; a route that counts before its create holds one less than the level.</param>
        public static FreeTierLimit For(LevelRole role, int overrideLimit)
            => Enum.IsDefined(role) ? new FreeTierLimit(overrideLimit) : throw UnknownLevel(role);

        private static ArgumentOutOfRangeException UnknownLevel(LevelRole role)
            => new(nameof(role), role, $"The level role {role} has no free-tier limit. Ask for {LevelRole.Leaf} or {LevelRole.FeatureLevel}.");
    }
}
