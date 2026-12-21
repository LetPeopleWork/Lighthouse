using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>
    /// One level's defaults on a connection. A setting missing from <see cref="Offered"/> is not offered on this level, and
    /// its value is ignored. A null <see cref="Version"/> means no defaults were stored for this level yet.
    /// </summary>
    public sealed record LevelDefaultsOnLevel(
        LevelId Level,
        LevelPosition Position,
        IReadOnlySet<SharedSetting> Offered,
        LevelDefaults Values,
        Guid? Version);
}
