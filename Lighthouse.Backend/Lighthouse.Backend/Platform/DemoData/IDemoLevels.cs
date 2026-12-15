using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;

namespace Lighthouse.Backend.Platform.DemoData
{
    /// <summary>The levels the demo data loads onto: the Teams, the level right above them, and a level on top when a scenario asks for one.</summary>
    public interface IDemoLevels
    {
        /// <summary>Removes every level above the one right above the Teams, top first. Each must hold no unit any more.</summary>
        Task KeepOnlyTheTeamsAndTheLevelRightAboveThem();

        /// <summary>
        /// The level on top, added with these words when only the Teams and the level right above them are held. None when no
        /// level can be added, such as without Premium or before the levels are built.
        /// </summary>
        Task<LevelId?> ALevelAboveTheOneRightAboveTheTeams(LevelNames names);
    }
}
