namespace Lighthouse.Backend.API.DTO
{
    /// <summary>An admin's edit of one level's defaults; a member left out is kept as stored.</summary>
    /// <param name="Version">The defaults version the edit was made on, so an edit of defaults changed meanwhile is refused.</param>
    public sealed record LevelDefaultsSaveDto(
        IReadOnlyList<ParentSourceEntryDto>? ParentSources,
        EstimationDefaultDto? Estimation,
        int? DependencyField,
        int? SizeEstimateField,
        int? FeatureOwnerField,
        string? Version,
        bool StartUpdates);
}
