using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    public abstract record MappingWriteOutcome
    {
        private MappingWriteOutcome()
        {
        }

        public sealed record Done : MappingWriteOutcome;

        /// <param name="ConnectionId">The connection that does not exist; of a copy, the target when both are missing.</param>
        public sealed record ConnectionNotFound(int ConnectionId) : MappingWriteOutcome;

        /// <param name="Level">The level the write named that is not held, when the write named several.</param>
        public sealed record LevelNotFound(LevelId? Level = null) : MappingWriteOutcome;

        /// <summary>The type was empty or blank.</summary>
        public sealed record TypeMissing : MappingWriteOutcome;

        /// <param name="Type">The type in the spelling the level holds it.</param>
        public sealed record AlreadyOnLevel(string Type) : MappingWriteOutcome;

        /// <param name="Type">The type as the caller wrote it, since the level does not hold it.</param>
        public sealed record NotOnLevel(string Type) : MappingWriteOutcome;

        /// <summary>The mapping, or the units reading it, changed after the admin read them, so nothing was written.</summary>
        public sealed record ChangedMeanwhile : MappingWriteOutcome;

        /// <summary>The connection's tracker does not use item types, so there is nothing to map.</summary>
        public sealed record ConnectorUsesNoItemTypes : MappingWriteOutcome;

        /// <summary>The connection's tracker cannot fill the level, so it takes no types there.</summary>
        /// <param name="Tracker">The tracker of the connection.</param>
        /// <param name="HighestLevel">The word of the highest held level the tracker fills.</param>
        public sealed record LevelNotFilledByConnector(WorkTrackingSystems Tracker, string HighestLevel) : MappingWriteOutcome;

        /// <summary>The source is the target itself.</summary>
        public sealed record SameConnection : MappingWriteOutcome;

        /// <summary>The source and the target connect to different kinds of tracker.</summary>
        public sealed record DifferentTrackerKind : MappingWriteOutcome;

        /// <summary>The target already lists what the source lists, so nothing was written.</summary>
        public sealed record AlreadyTheSame : MappingWriteOutcome;
    }
}
