using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>A connection's write-back mappings and the connection version a change to them has to name.</summary>
    public sealed record ConnectionWriteBackMappingsDto(IReadOnlyList<WriteBackMappingDefinitionDto> Mappings, Guid ConcurrencyToken)
    {
        public static ConnectionWriteBackMappingsDto From(IEnumerable<WriteBackMappingDefinition> mappings, Guid concurrencyToken)
            => new([.. mappings.Select(mapping => new WriteBackMappingDefinitionDto(mapping))], concurrencyToken);
    }
}
