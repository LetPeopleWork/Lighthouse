using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// One level's shared defaults. A setting the level does not offer is left out of the JSON; one it offers but
    /// that is not set is written as null.
    /// </summary>
    public sealed record LevelDefaultsDto(
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] IReadOnlyList<ParentSourceEntryDto>? ParentSources,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] EstimationDefaultDto? Estimation,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int? DependencyField,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int? SizeEstimateField,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int? FeatureOwnerField);
}
