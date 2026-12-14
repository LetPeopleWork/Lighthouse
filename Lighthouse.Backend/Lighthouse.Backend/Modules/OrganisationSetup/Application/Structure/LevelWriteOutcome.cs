namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public abstract record LevelWriteOutcome
    {
        private LevelWriteOutcome()
        {
        }

        public sealed record Done : LevelWriteOutcome;

        public sealed record NotFound : LevelWriteOutcome;

        /// <param name="Fields">Every name left empty or blank, such as UnitSingular or ItemPlural.</param>
        public sealed record NameMissing(IReadOnlyList<string> Fields) : LevelWriteOutcome;

        /// <summary>Another write changed the structure after it was read, so nothing was saved.</summary>
        public sealed record ChangedMeanwhile : LevelWriteOutcome;

        /// <summary>The level still holds units, so it was not removed.</summary>
        /// <param name="UnitPlural">The level's unit word in the plural, such as Portfolios.</param>
        public sealed record StillHoldsUnits(int Count, string UnitPlural) : LevelWriteOutcome;

        /// <summary>The level above exists already; Lighthouse holds two levels at most for now.</summary>
        public sealed record AlreadyThere : LevelWriteOutcome;

        /// <summary>The add would leave more than two levels, which needs a Premium license.</summary>
        public sealed record NeedsPremium : LevelWriteOutcome;
    }
}
