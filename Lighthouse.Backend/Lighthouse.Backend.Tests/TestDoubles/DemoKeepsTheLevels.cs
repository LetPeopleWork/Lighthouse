using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>The demo levels of a test that does not care about levels: nothing is added or removed, so a scenario loads on the levels held.</summary>
    public sealed class DemoKeepsTheLevels : IDemoLevels
    {
        public Task KeepOnlyTheTeamsAndTheLevelRightAboveThem() => Task.CompletedTask;

        public Task<LevelId?> ALevelAboveTheOneRightAboveTheTeams(NewLevelWords words) => Task.FromResult<LevelId?>(null);
    }
}
