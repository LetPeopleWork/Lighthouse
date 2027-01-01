namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>What an admin reads when a change to the levels is refused, the same over every API.</summary>
    public static class LevelSentences
    {
        public const string LeafLevelStays = "The level where the work is done cannot be removed.";

        public const string ChangedMeanwhile = "Someone changed the levels meanwhile. Load them again and retry.";

        public const string RenameChangedMeanwhile = "Someone else changed the levels at the same time. Read the levels again under Organization, Structure & terms, and rename the level from what is shown there.";

        public const string ThirdLevelNeedsPremium = "More than two levels need a Premium license. Add a Premium license under Settings, then add the level again.";

        public const string NoSuchUpgradeNote = "Read the upgrade notes again under Organization, Structure & terms, and dismiss a type line that is shown there.";

        public static string NotTheTopLevel(int level) => $"Level {level} has a level above it. Only the top level can be removed, once it holds no unit.";

        public static string NothingToRemoveAbove(string leafUnitPlural) => $"There is no level above {leafUnitPlural} to remove.";

        public static string StillHoldsUnits(LevelWriteOutcome.StillHoldsUnits holding) => $"Delete the {holding.Count} {holding.UnitPlural} first to remove this level.";

        public static string LevelAboveExists(string leafUnitPlural) => $"The level above {leafUnitPlural} exists already.";

        public static string NamesMissing(IReadOnlyList<string> fields, string tryAgain) => $"Give {string.Join(", ", fields)} a name that is not blank and {tryAgain} again.";
    }
}
