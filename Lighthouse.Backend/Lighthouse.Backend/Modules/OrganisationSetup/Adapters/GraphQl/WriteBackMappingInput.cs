using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Id">Left out for a mapping that is new.</param>
    public sealed record WriteBackMappingInput(int? Id, WriteBackValueSource ValueSource, int? AdditionalFieldId, WriteBackTargetValueType TargetValueType, string? DateFormat)
    {
        internal WriteBackMappingDefinition Entered(WriteBackAppliesTo appliesTo) => new()
        {
            Id = Math.Max(Id ?? 0, 0),
            AppliesTo = appliesTo,
            ValueSource = ValueSource,
            AdditionalFieldDefinitionId = AdditionalFieldId,
            TargetValueType = TargetValueType,
            DateFormat = DateFormat,
        };
    }
}
