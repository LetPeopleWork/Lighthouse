using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>Renames a level, if the plan includes that.</summary>
    public sealed class LevelRenaming(SetUpLicence license, ILevelAdministration levelAdministration)
    {
        public async Task<LevelWriteOutcome> Rename(LevelId level, LevelNames names)
            => license.CoversPremiumChanges()
                ? await levelAdministration.Rename(level, names)
                : new LevelWriteOutcome.NeedsPremium();
    }
}
