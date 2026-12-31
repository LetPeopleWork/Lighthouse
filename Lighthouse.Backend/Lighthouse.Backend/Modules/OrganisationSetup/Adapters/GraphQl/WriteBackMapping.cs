using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Level">1 for the leaf level, 2 for the level above.</param>
    public sealed record WriteBackMapping(int Id, int Level, WriteBackValueSource ValueSource, int? AdditionalFieldId, WriteBackTargetValueType TargetValueType, string? DateFormat)
    {
        internal static WriteBackMapping Of(WriteBackMappingDefinition mapping)
            => new(mapping.Id, WriteBackLevel.NumberOf(mapping.AppliesTo), mapping.ValueSource, mapping.AdditionalFieldDefinitionId, mapping.TargetValueType, mapping.DateFormat);
    }
}
