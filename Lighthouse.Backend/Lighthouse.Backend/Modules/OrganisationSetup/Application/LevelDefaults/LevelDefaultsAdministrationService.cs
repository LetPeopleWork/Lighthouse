using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
#pragma warning disable CS9113 // The read of the stored defaults is not built yet; these are the collaborators it reads through.
    public sealed class LevelDefaultsAdministrationService(
        IConnectionReader connections,
        IOrganisationStructureStore structureStore) : ILevelDefaultsAdministration
#pragma warning restore CS9113
    {
        public Task<LevelDefaultsRead> Read(int connectionId, CancellationToken cancellationToken)
            => Task.FromResult<LevelDefaultsRead>(new LevelDefaultsRead.ConnectionNotFound(connectionId));
    }
}
