using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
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
                MappingSentences.ConnectionNotFound(connectionId));

        public static ObjectResult LevelNotFound(this ControllerBase controller, int level)
            => controller.RefusedWithCode(
                StatusCodes.Status404NotFound,
                LevelNotFoundCode,
                "Level not found",
                $"{MappingSentences.LevelNotFound(level)} Read the levels with GET api/latest/levels and name a level by the number in its level field.");

        public static ObjectResult ItemTypeMissing(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                ItemTypeMissingCode,
                "Item type missing",
                MappingSentences.TypeMissing);

        public static ObjectResult ItemTypeAlreadyOnLevel(this ControllerBase controller, string type)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                ItemTypeAlreadyOnLevelCode,
                "Item type already on the level",
                MappingSentences.AlreadyOnLevel(type));

        public static ObjectResult ItemTypeNotOnLevel(this ControllerBase controller, string type)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                ItemTypeNotOnLevelCode,
                "Item type not on the level",
                MappingSentences.NotOnLevel(type));

        public static ObjectResult ConnectorUsesNoItemTypes(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                ConnectorUsesNoItemTypesCode,
                "Connector uses no item types",
                MappingSentences.ConnectorUsesNoItemTypes);

        public static ObjectResult LevelNotFilledByConnector(this ControllerBase controller, WorkTrackingSystems tracker, string highestLevel)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                LevelNotFilledByConnectorCode,
                "Level not filled by the connector",
                MappingSentences.LevelNotFilledByConnector(tracker, highestLevel));

        public static ObjectResult MappingChangedMeanwhile(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                MappingChangedMeanwhileCode,
                "Mapping changed meanwhile",
                MappingSentences.ChangedMeanwhile);

        public static ObjectResult SameConnection(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                SameConnectionCode,
                "Same connection",
                MappingSentences.SameConnection);

        public static ObjectResult DifferentTrackerKind(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                DifferentTrackerKindCode,
                "Different tracker kind",
                MappingSentences.DifferentTrackerKind);

        public static ObjectResult MappingAlreadyTheSame(this ControllerBase controller)
            => controller.RefusedWithCode(
                StatusCodes.Status409Conflict,
                MappingAlreadyTheSameCode,
                "Mapping already the same",
                MappingSentences.AlreadyTheSame);
    }
}
