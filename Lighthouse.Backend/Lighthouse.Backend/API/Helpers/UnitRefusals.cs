using Lighthouse.Backend.API.Filters;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>How a Team or Portfolio route answers a save or a refresh that Organisation set-up refused.</summary>
    public static class UnitRefusals
    {
        public const string TeamItemTypeNotOnLevel = "team-item-type-not-on-level";

        public const string PortfolioItemTypeNotOnLevel = "portfolio-item-type-not-on-level";

        public const string UnitNeedsItemTypes = "unit-needs-item-types";

        public const string LevelRemovedCode = "level-removed";

        public static ObjectResult ItemTypeNotOnLevel(this ControllerBase controller, string code, UnitSaveOutcome.ItemTypeNotMapped refused)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                code,
                "Item type not on the level",
                $"{refused.Type} is not on the {refused.LevelName} level of {refused.ConnectionName}. Pick item types from the ones that connection lists for the {refused.LevelName} level, and save again; nothing was saved.");

        public const string LevelNotFilledByConnectionCode = "level-not-filled-by-connection";

        /// <summary>The refusal a create or a validate answers when Organisation set-up refused the unit, or null when it did not.</summary>
        public static ObjectResult? RefusalOf(this ControllerBase controller, string itemTypeCode, UnitSaveOutcome? outcome) => outcome switch
        {
            UnitSaveOutcome.ItemTypeNotMapped refused => controller.ItemTypeNotOnLevel(itemTypeCode, refused),
            UnitSaveOutcome.LevelNotFilledByConnection refused => controller.LevelNotFilledByConnection(refused),
            _ => null,
        };

        public static ObjectResult LevelNotFilledByConnection(this ControllerBase controller, UnitSaveOutcome.LevelNotFilledByConnection refused)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                LevelNotFilledByConnectionCode,
                "Level not filled by the connection",
                $"{refused.ConnectionName} is a {refused.Tracker} connection, which fills the levels up to the {refused.HighestLevel} level only, so it cannot hold a {refused.LevelName}. "
                + $"Pick a connection to a tracker that fills the {refused.LevelName} level, or add a unit on the {refused.HighestLevel} level or below; nothing was saved.");

        /// <param name="unitWord">The organisation's word for a unit of the removed level, such as Portfolio.</param>
        public static ObjectResult LevelRemoved(this ControllerBase controller, string unitWord)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                LevelRemovedCode,
                "Level removed",
                $"There is no {unitWord} level. A System Admin adds it back in Organization, Structure & terms.");

        public static ObjectResult LevelsChangedMeanwhile(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                LevelsController.LevelChangedMeanwhileCode,
                "Levels changed meanwhile",
                LevelSentences.ChangedMeanwhile);

        /// <summary>The answer a save gets that someone else's change overtook, the same a stale unit token gets.</summary>
        public static ObjectResult SavedByAnotherMeanwhile(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                ConcurrencyConflictExceptionFilter.ConflictCode,
                "Concurrency conflict",
                ConcurrencyConflictExceptionFilter.ConflictMessage);

        public static ObjectResult NeedsItemTypes(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                UnitNeedsItemTypes,
                "Item types needed",
                "This unit reads no item types, so a refresh would find nothing; its data is kept. Tick at least one item type in its settings, save, and refresh again.");
    }
}
