using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>Changes the levels through the same administration a System Admin uses, so the demo keeps every rule a level change keeps.</summary>
    public sealed class DemoLevels(IOrganisationStructureQuery structureQuery, ILevelAdministration levelAdministration, ILogger<DemoLevels> logger) : IDemoLevels
    {
        public async Task KeepOnlyTheTeamsAndTheLevelRightAboveThem()
        {
            while (await TopLevelAboveTheOneRightAboveTheTeams() is { } top)
            {
                var outcome = await levelAdministration.RemoveLevelAbove();
                if (outcome is not LevelWriteOutcome.Done)
                {
                    logger.LogWarning("The demo data kept level {Level} above the level right above the Teams: removing it answered {Outcome}. Remove the units on it, then load the demo data again.", top.ToNumber(), outcome);
                    return;
                }
            }
        }

        public async Task<LevelId?> ALevelAboveTheOneRightAboveTheTeams(NewLevelWords words)
        {
            if (await TopLevelAboveTheOneRightAboveTheTeams() is { } held)
            {
                return held;
            }

            var outcome = await levelAdministration.AddLevelOnTop(new LevelNames(words.UnitSingular, words.UnitPlural, words.ItemSingular, words.ItemPlural));
            if (outcome is not LevelWriteOutcome.Done)
            {
                logger.LogInformation("The demo data loads without a level above the level right above the Teams: adding it answered {Outcome}.", outcome);
                return null;
            }

            return await TopLevelAboveTheOneRightAboveTheTeams();
        }

        private async Task<LevelId?> TopLevelAboveTheOneRightAboveTheTeams()
        {
            if (await StructureRead.Of(structureQuery, CancellationToken.None) is not StructureRead.Migrated migrated)
            {
                return null;
            }

            var levels = migrated.Structure.Levels;
            var rightAboveTheTeams = levels.FirstOrDefault(level => level.Position.IsRightAboveTheLeaf);
            var top = levels.MaxBy(level => level.Position);
            return rightAboveTheTeams is not null && top is not null && top.Position.IsAbove(rightAboveTheTeams.Position) ? top.Level : null;
        }
    }
}
