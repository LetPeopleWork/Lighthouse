using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public abstract record UnitSaveOutcome
    {
        private UnitSaveOutcome()
        {
        }

        public sealed record UnitSaved(UnitId Unit) : UnitSaveOutcome;

        /// <summary>The save names an item type the unit's connection does not map to the unit's level; nothing was saved.</summary>
        public sealed record ItemTypeNotMapped(string Type, string LevelName, string ConnectionName) : UnitSaveOutcome;

        /// <summary>The unit's connection is to a tracker that cannot fill the unit's level, so nothing was saved.</summary>
        /// <param name="LevelName">The organisation's word for a unit of the level it cannot fill.</param>
        /// <param name="HighestLevel">The word of the highest level the tracker fills.</param>
        public sealed record LevelNotFilledByConnection(WorkTrackingSystems Tracker, string ConnectionName, string LevelName, string HighestLevel) : UnitSaveOutcome;

        public sealed record UnitToSaveNotFound(UnitId Unit) : UnitSaveOutcome;

        /// <summary>The unit's level is removed, so no unit can be created on it; nothing was saved.</summary>
        public sealed record LevelRemoved : UnitSaveOutcome;

        /// <summary>No level with this number holds the unit, so nothing was saved.</summary>
        public sealed record LevelNotFound(LevelId Level) : UnitSaveOutcome;

        /// <summary>The structure kept changing while the unit was created, so nothing was saved.</summary>
        public sealed record ChangedMeanwhile : UnitSaveOutcome;
    }
}
