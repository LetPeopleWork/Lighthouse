using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    public interface ILevelDefaultsAdministration
    {
        Task<LevelDefaultsRead> Read(int connectionId, CancellationToken cancellationToken);

        Task<LevelDefaultsWriteOutcome> Set(int connectionId, LevelId level, LevelDefaultsEdit edit, Guid? version, bool startUpdates, CancellationToken cancellationToken);
    }
}
