using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>
    /// The settings screen gives a field it has not saved yet a negative placeholder id, and a write-back
    /// mapping pointing at that field carries the same placeholder. The database knows nothing of it, so
    /// the mapping is linked to the new field object instead and picks up the real id when both are saved.
    /// </summary>
    public sealed class NewAdditionalFieldTargets
    {
        private readonly Dictionary<int, AdditionalFieldDefinition> fieldsByPlaceholderId = [];

        public AdditionalFieldDefinition CreateField(AdditionalFieldDefinitionDto fieldDto)
        {
            var placeholderId = fieldDto.Id;
            var field = fieldDto.ToModel();

            if (placeholderId < 0)
            {
                fieldsByPlaceholderId[placeholderId] = field;
            }

            return field;
        }

        public AdditionalFieldDefinition? FieldNamedBy(int? fieldId)
            => fieldId is < 0 && fieldsByPlaceholderId.TryGetValue(fieldId.Value, out var newField) ? newField : null;

        public WriteBackMappingDefinition CreateMapping(WriteBackMappingDefinitionDto mappingDto)
        {
            var mapping = mappingDto.ToModel();

            // An unmatched placeholder is kept so the validator can reject it before anything is saved.
            if (FieldNamedBy(mapping.AdditionalFieldDefinitionId) is { } newField)
            {
                mapping.AdditionalFieldDefinition = newField;
                mapping.AdditionalFieldDefinitionId = null;
            }

            return mapping;
        }
    }
}
