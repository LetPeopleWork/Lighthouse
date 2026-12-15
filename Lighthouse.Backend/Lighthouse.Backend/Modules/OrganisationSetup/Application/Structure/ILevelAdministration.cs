using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface ILevelAdministration
    {
        /// <param name="level">The stored level key, such as Team or Portfolio.</param>
        Task<LevelWriteOutcome> Rename(LevelId level, LevelNames names);

        Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type);

        Task<LevelWriteOutcome> RemoveLevelAbove();

        Task<LevelWriteOutcome> AddLevelAbove();

        /// <param name="below">The level the new level goes directly above.</param>
        Task<LevelWriteOutcome> AddLevelAbove(LevelId below, LevelNames names);

        /// <summary>Adds a level on top of the levels the organization holds.</summary>
        Task<LevelWriteOutcome> AddLevelOnTop(LevelNames names);
    }
}
