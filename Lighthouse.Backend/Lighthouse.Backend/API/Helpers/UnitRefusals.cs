using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.API.Filters;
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
                LevelsController.LevelsChangedMeanwhileDetail);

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
