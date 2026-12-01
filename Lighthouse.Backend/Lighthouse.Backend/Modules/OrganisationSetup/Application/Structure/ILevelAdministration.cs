namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface ILevelAdministration
    {
        /// <param name="level">The stored level key, such as Team or Portfolio.</param>
        Task<LevelWriteOutcome> Rename(string level, LevelNames names);

        Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type);

        Task<LevelWriteOutcome> RemoveLevelAbove();

        Task<LevelWriteOutcome> AddLevelAbove();
    }
}
