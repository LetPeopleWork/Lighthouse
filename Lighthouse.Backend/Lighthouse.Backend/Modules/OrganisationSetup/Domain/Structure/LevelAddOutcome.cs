using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public abstract record LevelAddOutcome
    {
        private LevelAddOutcome()
        {
        }

        public sealed record Added(LevelId Level) : LevelAddOutcome;

        public sealed record AlreadyThere : LevelAddOutcome;
    }
}
