using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;

namespace Lighthouse.Backend.Modules.Licensing.Domain
{
    /// <summary>The free-tier limit of each level.</summary>
    public static class FreeTierLimits
    {
        public static int DefaultFor(LevelRole role) => DefaultFreeTierLimit.Of(role).Limit;

        /// <param name="overrideLimit">The limit a route counts against; a route that counts before its create holds one less than the level.</param>
        public static FreeTierLimit For(LevelRole role, int overrideLimit)
        {
            // Only a level that has a default limit can be counted against one.
            _ = DefaultFreeTierLimit.Of(role);
            return new FreeTierLimit(overrideLimit);
        }
    }
}
