using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    /// <summary>Which shared settings a level offers, decided by where the level sits and which tracker the connection talks to.</summary>
    public static class SharedSettingCatalogue
    {
        public static IReadOnlySet<SharedSetting> OfferedOn(LevelPosition position, WorkTrackingSystems tracker)
            => new HashSet<SharedSetting>();
    }
}
