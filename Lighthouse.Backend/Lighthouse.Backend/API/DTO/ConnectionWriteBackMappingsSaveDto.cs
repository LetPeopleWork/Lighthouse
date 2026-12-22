using System.ComponentModel.DataAnnotations;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>The whole wanted list of one scope and the version it was read at.</summary>
    public sealed class ConnectionWriteBackMappingsSaveDto
    {
        // Nullable so that a member left out is refused instead of being read as an empty list or version.
        [Required]
        public List<ScopedWriteBackMappingDto>? Mappings { get; set; }

        [Required]
        public Guid? ConcurrencyToken { get; set; }
    }

    /// <summary>A mapping of the scope the route names, so it carries none of its own.</summary>
    public sealed class ScopedWriteBackMappingDto
    {
        public int Id { get; set; }

        public WriteBackValueSource ValueSource { get; set; }

        public int? AdditionalFieldDefinitionId { get; set; }

        public WriteBackTargetValueType TargetValueType { get; set; } = WriteBackTargetValueType.Date;

        public string? DateFormat { get; set; }

        public WriteBackMappingDefinition ToModel(WriteBackAppliesTo appliesTo) => new()
        {
            Id = Math.Max(Id, 0),
            ValueSource = ValueSource,
            AppliesTo = appliesTo,
            AdditionalFieldDefinitionId = AdditionalFieldDefinitionId,
            TargetValueType = TargetValueType,
            DateFormat = DateFormat,
        };
    }
}
