using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public abstract record RenameOutcome
    {
        private RenameOutcome()
        {
        }

        public sealed record Renamed(LevelId Level) : RenameOutcome;

        public sealed record LevelNotFound(LevelId Level) : RenameOutcome;

        /// <param name="Fields">Every one of the four names left empty or blank, in the order UnitSingular, UnitPlural, ItemSingular, ItemPlural.</param>
        public sealed record NameMissing(LevelId Level, IReadOnlyList<string> Fields) : RenameOutcome;
    }
}
