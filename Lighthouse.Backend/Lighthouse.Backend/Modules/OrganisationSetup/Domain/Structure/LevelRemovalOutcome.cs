using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public abstract record LevelRemovalOutcome
    {
        private LevelRemovalOutcome()
        {
        }

        public sealed record Removed(LevelId Level) : LevelRemovalOutcome;

        /// <param name="UnitName">The words of the level that holds the units, so the refusal can name them.</param>
        public sealed record StillHoldsUnits(int Count, TermPair UnitName) : LevelRemovalOutcome;

        public sealed record NoLevelAbove : LevelRemovalOutcome;
    }
}
