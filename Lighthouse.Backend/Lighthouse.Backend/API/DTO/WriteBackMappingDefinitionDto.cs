using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.API.DTO
{
    public class WriteBackMappingDefinitionDto
    {
        public WriteBackMappingDefinitionDto()
        {
        }

        public WriteBackMappingDefinitionDto(WriteBackMappingDefinition mapping)
        {
            Id = mapping.Id;
            ValueSource = mapping.ValueSource;
            AppliesTo = mapping.AppliesTo;
            AdditionalFieldDefinitionId = mapping.AdditionalFieldDefinitionId;
            TargetValueType = mapping.TargetValueType;
            DateFormat = mapping.DateFormat;
        }

        public int Id { get; set; }

        public WriteBackValueSource ValueSource { get; set; }

        public WriteBackAppliesTo AppliesTo { get; set; }

        public int? AdditionalFieldDefinitionId { get; set; }

        public WriteBackTargetValueType TargetValueType { get; set; } = WriteBackTargetValueType.Date;

        public string? DateFormat { get; set; }

        public WriteBackMappingDefinition ToModel(AdditionalFieldDefinition? newField = null)
        {
            if (Id < 0)
            {
                Id = 0;
            }

            return new WriteBackMappingDefinition
            {
                Id = Id,
                ValueSource = ValueSource,
                AppliesTo = AppliesTo,
                AdditionalFieldDefinition = newField,
                // An unmatched placeholder is kept so the validator can reject it before anything is saved.
                AdditionalFieldDefinitionId = newField is null ? AdditionalFieldDefinitionId : null,
                TargetValueType = TargetValueType,
                DateFormat = DateFormat
            };
        }
    }
}
