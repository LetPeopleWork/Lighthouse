using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record ConnectionMappingDto(int ConnectionId, bool UsesItemTypes, string Version, IReadOnlyList<MappedLevelDto> Levels)
    {
        public static ConnectionMappingDto From(ConnectionMappingDetail mapping)
            => new(mapping.ConnectionId, mapping.UsesItemTypes, mapping.Version, [.. mapping.Levels.Select(MappedLevelDto.From)]);

        /// <summary>The mapping with each level's defaults; a level the defaults read does not name carries none.</summary>
        public static ConnectionMappingDto From(ConnectionMappingDetail mapping, LevelDefaultsRead? defaults)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            var byLevel = defaults is LevelDefaultsRead.Found found ? found.Levels.ToDictionary(level => level.Level) : [];
            return new(mapping.ConnectionId, mapping.UsesItemTypes, mapping.Version, [.. mapping.Levels.Select(level => MappedLevelDto.From(level, byLevel.GetValueOrDefault(level.Level)))]);
        }
    }
}
