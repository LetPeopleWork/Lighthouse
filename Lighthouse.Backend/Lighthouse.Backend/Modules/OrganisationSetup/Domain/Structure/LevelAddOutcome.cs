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

        /// <summary>The organisation holds no level with the id the new level was to go above.</summary>
        public sealed record NotFound(LevelId Below) : LevelAddOutcome;

        /// <param name="Fields">Every name left empty or blank, such as UnitSingular or ItemPlural.</param>
        public sealed record NameMissing(IReadOnlyList<string> Fields) : LevelAddOutcome;

        /// <summary>The add would leave more levels than the licence allows.</summary>
        public sealed record NeedsPremium : LevelAddOutcome;
    }
}
