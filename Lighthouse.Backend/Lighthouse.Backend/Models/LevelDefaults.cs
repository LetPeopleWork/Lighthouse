namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// The settings every unit of one level on one connection follows while it keeps its level's default. A null field id
    /// means no field is set; null parent sources mean the tracker's own parent.
    /// </summary>
    public sealed record LevelDefaults(
        ParentSources? ParentSources,
        EstimationBundle Estimation,
        int? DependencyFieldId,
        int? SizeEstimateFieldId,
        int? FeatureOwnerFieldId)
    {
        public static LevelDefaults Empty { get; } = new(null, EstimationBundle.None, null, null, null);
    }
}
