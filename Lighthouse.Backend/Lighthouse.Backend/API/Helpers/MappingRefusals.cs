using Lighthouse.Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>How a connection mapping route answers a read or a write the mapping refused.</summary>
    public static class MappingRefusals
    {
        public const string ConnectionNotFoundCode = "connection-not-found";

        public const string LevelNotFoundCode = "level-not-found";

        public const string ItemTypeMissingCode = "item-type-missing";

        public const string ItemTypeAlreadyOnLevelCode = "item-type-already-on-level";

        public const string ItemTypeNotOnLevelCode = "item-type-not-on-level";

        public const string ConnectorUsesNoItemTypesCode = "connector-uses-no-item-types";

        public const string LevelNotFilledByConnectorCode = "level-not-filled-by-connector";

        public const string MappingChangedMeanwhileCode = "mapping-changed-meanwhile";

        public const string SameConnectionCode = "same-connection";

        public const string DifferentTrackerKindCode = "different-tracker-kind";

        public const string MappingAlreadyTheSameCode = "mapping-already-the-same";

        public static ObjectResult ConnectionNotFound(this ControllerBase controller, int connectionId)
            => controller.RefusedWithCode(
                StatusCodes.Status404NotFound,
                ConnectionNotFoundCode,
                "Connection not found",
                $"There is no connection {connectionId}, so it has no mapping. It may have been deleted meanwhile; load the connections again and pick one of them.");

        public static ObjectResult LevelNotFound(this ControllerBase controller, int level)
            => controller.RefusedWithCode(
                StatusCodes.Status404NotFound,
                LevelNotFoundCode,
                "Level not found",
                $"There is no level {level}, so nothing on it was read or changed. Read the levels with GET api/latest/levels and name a level by the number in its level field.");

        public static ObjectResult ItemTypeMissing(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                ItemTypeMissingCode,
                "Item type missing",
                "The item type has no name, so nothing was changed. Give the type a name that is not blank and send it again.");

        public static ObjectResult ItemTypeAlreadyOnLevel(this ControllerBase controller, string type)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                ItemTypeAlreadyOnLevelCode,
                "Item type already on the level",
                $"{type} is already on this level, so nothing was added. A level lists each type once.");

        public static ObjectResult ItemTypeNotOnLevel(this ControllerBase controller, string type)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                ItemTypeNotOnLevelCode,
                "Item type not on the level",
                $"{type} is not on this level, so nothing was removed. Load the mapping again and remove a type the level lists.");

        public static ObjectResult ConnectorUsesNoItemTypes(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                ConnectorUsesNoItemTypesCode,
                "Connector uses no item types",
                "Linear does not use types; nothing to map.");

        public static ObjectResult LevelNotFilledByConnector(this ControllerBase controller, WorkTrackingSystems tracker, string highestLevel)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                LevelNotFilledByConnectorCode,
                "Level not filled by the connector",
                $"{tracker} fills the levels up to the {highestLevel} level only, so this level takes no item types from this connection and nothing was changed. "
                + $"Map types on the {highestLevel} level or a level below it, and read this level through a connection to a tracker that fills it.");

        public static ObjectResult MappingChangedMeanwhile(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                MappingChangedMeanwhileCode,
                "Mapping changed meanwhile",
                "The mapping or the units reading it changed since you looked. Load the mapping again and confirm.");

        public static ObjectResult SameConnection(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                SameConnectionCode,
                "Same connection",
                "The mapping cannot be copied from a connection onto itself, so nothing was changed. Pick another connection of the same kind of tracker as the source.");

        public static ObjectResult DifferentTrackerKind(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                DifferentTrackerKindCode,
                "Different tracker kind",
                "Copy a mapping only from a connection to the same kind of tracker.");

        public static ObjectResult MappingAlreadyTheSame(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                MappingAlreadyTheSameCode,
                "Mapping already the same",
                "The mapping is already the same.");
    }
}
