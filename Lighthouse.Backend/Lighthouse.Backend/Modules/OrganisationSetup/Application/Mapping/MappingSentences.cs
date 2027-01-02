using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>What an admin reads when a connection mapping cannot be read or changed, the same over every API.</summary>
    public static class MappingSentences
    {
        public const string TypeMissing = "The item type has no name, so nothing was changed. Give the type a name that is not blank and send it again.";

        public const string ConnectorUsesNoItemTypes = "Linear does not use types; nothing to map.";

        public const string ChangedMeanwhile = "The mapping or the units reading it changed since you looked. Load the mapping again and confirm.";

        public const string SameConnection = "The mapping cannot be copied from a connection onto itself, so nothing was changed. Pick another connection of the same kind of tracker as the source.";

        public const string DifferentTrackerKind = "Copy a mapping only from a connection to the same kind of tracker.";

        public const string AlreadyTheSame = "The mapping is already the same.";

        public static string ConnectionNotFound(int connectionId)
            => $"There is no connection {connectionId}, so it has no mapping. It may have been deleted meanwhile; load the connections again and pick one of them.";

        /// <summary>Each API adds where its callers read the levels.</summary>
        public static string LevelNotFound(int level) => $"There is no level {level}, so nothing on it was read or changed.";

        public static string AlreadyOnLevel(string type) => $"{type} is already on this level, so nothing was added. A level lists each type once.";

        public static string NotOnLevel(string type) => $"{type} is not on this level, so nothing was removed. Load the mapping again and remove a type the level lists.";

        public static string LevelNotFilledByConnector(WorkTrackingSystems tracker, string highestLevel)
            => $"{tracker} fills the levels up to the {highestLevel} level only, so this level takes no item types from this connection and nothing was changed. "
                + $"Map types on the {highestLevel} level or a level below it, and read this level through a connection to a tracker that fills it.";
    }
}
