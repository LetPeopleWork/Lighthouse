using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record ConnectionMappingDto(int ConnectionId, bool UsesItemTypes, string Version, IReadOnlyList<MappedLevelDto> Levels)
    {
        public static ConnectionMappingDto From(ConnectionMappingDetail mapping)
            => new(mapping.ConnectionId, mapping.UsesItemTypes, mapping.Version, [.. mapping.Levels.Select(MappedLevelDto.From)]);
    }
}
