namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public abstract record LevelWriteOutcome
    {
        private LevelWriteOutcome()
        {
        }

        public sealed record Done : LevelWriteOutcome;

        public sealed record NotFound : LevelWriteOutcome;
    }
}
