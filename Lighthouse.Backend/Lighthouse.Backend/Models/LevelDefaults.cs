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

        // Two parent lists with the same entries in the same order are the same default, whichever object holds them.
        public bool Equals(LevelDefaults? other)
            => other is not null
               && ParentSourcesText == other.ParentSourcesText
               && Estimation.Equals(other.Estimation)
               && DependencyFieldId == other.DependencyFieldId
               && SizeEstimateFieldId == other.SizeEstimateFieldId
               && FeatureOwnerFieldId == other.FeatureOwnerFieldId;

        public override int GetHashCode()
            => HashCode.Combine(ParentSourcesText, Estimation, DependencyFieldId, SizeEstimateFieldId, FeatureOwnerFieldId);

        private string? ParentSourcesText => ParentSources?.ToStoredText();
    }
}
