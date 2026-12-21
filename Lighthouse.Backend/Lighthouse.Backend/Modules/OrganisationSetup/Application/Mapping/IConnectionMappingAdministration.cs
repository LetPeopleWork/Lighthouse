using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    public interface IConnectionMappingAdministration
    {
        Task<MappingRead> Read(int connectionId);

        /// <param name="level">The stored level key, such as Team or Portfolio.</param>
        /// <param name="type">The item type as the caller wrote it.</param>
        Task<ReadersRead> ReadersOf(int connectionId, LevelId level, string type);

        /// <param name="level">The stored level key, such as Team or Portfolio.</param>
        /// <param name="type">The item type as the caller wrote it; an empty or blank one is refused.</param>
        /// <param name="version">The version the mapping read answered; the add is refused when the mapping moved since.</param>
        Task<MappingWriteOutcome> Add(int connectionId, LevelId level, string type, string version);

        /// <param name="level">The stored level key, such as Team or Portfolio.</param>
        /// <param name="type">The item type as the caller wrote it.</param>
        /// <param name="version">The version the mapping read answered; the removal is refused when the mapping moved since.</param>
        /// <param name="confirmedUnits">The units the admin was shown as reading the type; the removal is refused when they differ from the units found.</param>
        Task<MappingWriteOutcome> Remove(int connectionId, LevelId level, string type, string version, IReadOnlyList<UnitId> confirmedUnits);

        /// <summary>The types a new connection of this tracker starts with, one list for each held level the tracker fills.</summary>
        Task<IReadOnlyList<ProposedLevel>> Proposals(WorkTrackingSystems tracker);

        /// <summary>
        /// Stores the lists the admin chose for a new connection, once and only while nothing is stored for it.
        /// Every list is checked before any is stored.
        /// </summary>
        Task<MappingWriteOutcome> SetStartingTypes(int connectionId, IReadOnlyList<LevelTypes> levels);

        /// <summary>What copying the source's mapping onto the target would change, and which units would stop reading a type.</summary>
        Task<CopyPreviewRead> CopyPreview(int targetConnectionId, int sourceConnectionId);

        /// <param name="targetVersion">The version of the target mapping the preview answered.</param>
        /// <param name="sourceVersion">The version of the source mapping the preview answered.</param>
        /// <param name="confirmedUnits">Every unit the preview named in StopReading; the copy is refused when they differ from the units found.</param>
        Task<MappingWriteOutcome> Copy(int targetConnectionId, int sourceConnectionId, string targetVersion, string sourceVersion, IReadOnlyList<UnitId> confirmedUnits);
    }
}
