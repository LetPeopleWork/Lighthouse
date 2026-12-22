using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>A connection's Additional Fields and the connection version a change to them has to name.</summary>
    public sealed record ConnectionAdditionalFieldsDto(IReadOnlyList<AdditionalFieldDefinitionDto> Fields, Guid ConcurrencyToken)
    {
        public static ConnectionAdditionalFieldsDto From(IEnumerable<AdditionalFieldDefinition> fields, Guid concurrencyToken)
            => new([.. fields.Select(field => new AdditionalFieldDefinitionDto(field))], concurrencyToken);
    }
}
