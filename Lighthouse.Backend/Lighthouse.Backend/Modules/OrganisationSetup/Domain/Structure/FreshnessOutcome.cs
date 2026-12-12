using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public abstract record FreshnessOutcome
    {
        private FreshnessOutcome()
        {
        }

        public sealed record Set(LevelId Level) : FreshnessOutcome;

        public sealed record LevelNotFound(LevelId Level) : FreshnessOutcome;
    }
}
