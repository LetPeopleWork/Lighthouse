namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface ILevelAdministration
    {
        Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type);
    }
}
