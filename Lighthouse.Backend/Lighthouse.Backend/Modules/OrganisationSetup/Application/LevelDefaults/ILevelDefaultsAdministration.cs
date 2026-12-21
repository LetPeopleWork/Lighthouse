namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    public interface ILevelDefaultsAdministration
    {
        Task<LevelDefaultsRead> Read(int connectionId, CancellationToken cancellationToken);
    }
}
