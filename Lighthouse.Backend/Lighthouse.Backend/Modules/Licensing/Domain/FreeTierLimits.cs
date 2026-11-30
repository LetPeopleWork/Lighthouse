using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Licensing.Domain
{
    /// <summary>The free-tier limit of each level.</summary>
    public static class FreeTierLimits
    {
        public static int DefaultFor(LevelRole role) => 0;

        public static FreeTierLimit For(LevelRole role, int overrideLimit) => new(0);
    }
}
