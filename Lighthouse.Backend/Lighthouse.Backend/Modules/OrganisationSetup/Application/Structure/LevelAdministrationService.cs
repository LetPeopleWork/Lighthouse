namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class LevelAdministrationService : ILevelAdministration
    {
        public Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type)
            => Task.FromResult<LevelWriteOutcome>(new LevelWriteOutcome.NotFound());
    }
}
