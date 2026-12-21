using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    /// <summary>What an admin sends for one level's defaults; a setting absent from <see cref="Sent"/> is left as stored.</summary>
    public sealed record LevelDefaultsEdit(IReadOnlyDictionary<SharedSetting, LevelDefaultValue> Sent);
}
