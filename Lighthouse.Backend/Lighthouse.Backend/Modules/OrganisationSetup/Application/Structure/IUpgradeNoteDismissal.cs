namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface IUpgradeNoteDismissal
    {
        Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type);
    }
}
