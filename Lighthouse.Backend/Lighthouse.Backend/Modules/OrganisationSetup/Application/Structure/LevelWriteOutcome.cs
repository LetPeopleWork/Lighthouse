using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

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

        /// <summary>The level above the leaf level exists already, so it cannot be added back.</summary>
        public sealed record AlreadyThere : LevelWriteOutcome;

        /// <summary>The change needs a Premium license: a third level, or a rename.</summary>
        public sealed record NeedsPremium : LevelWriteOutcome;

        /// <summary>A level was added, and this is it.</summary>
        public sealed record Added(LevelView Level) : LevelWriteOutcome;

        /// <summary>The start-up step that builds the levels has not run yet.</summary>
        public sealed record NotBuilt : LevelWriteOutcome;

        /// <summary>The level where the work is done is never removed.</summary>
        public sealed record LeafLevelStays : LevelWriteOutcome;

        /// <summary>The level asked for is not one above the leaf level, so nothing is there to remove.</summary>
        /// <param name="LeafUnitPlural">The leaf level's unit word in the plural, such as Teams.</param>
        public sealed record NothingToRemoveAbove(string LeafUnitPlural) : LevelWriteOutcome;

        /// <summary>The level asked for has a level above it, and only the top level is removed.</summary>
        public sealed record NotTheTopLevel : LevelWriteOutcome;

        /// <summary>There is no leaf level to add a level above.</summary>
        public sealed record NothingToAddAbove(string LeafUnitPlural) : LevelWriteOutcome;

        /// <summary>The level to add back above the leaf level exists already.</summary>
        public sealed record LevelAboveExists(string LeafUnitPlural) : LevelWriteOutcome;
    }
}
