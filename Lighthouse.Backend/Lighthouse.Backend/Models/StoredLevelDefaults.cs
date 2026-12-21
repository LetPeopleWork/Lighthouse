namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// One level's defaults as a connection stores them, with the version that changes whenever they change. Only the
    /// connection that holds it creates or changes it.
    /// </summary>
    public sealed class StoredLevelDefaults
    {
        // Storage builds it from its columns.
        private StoredLevelDefaults()
        {
        }

        internal StoredLevelDefaults(LevelId level, LevelDefaults values)
        {
            LevelKey = level.Id;
            Store(values);
        }

        public int LevelKey { get; private set; }

        public ParentSources? ParentSources { get; private set; }

        public int? EstimationFieldId { get; private set; }

        public string? EstimationUnit { get; private set; }

        public bool UseNonNumericEstimation { get; private set; }

        public List<string> EstimationCategoryValues { get; private set; } = [];

        public int? DependencyFieldId { get; private set; }

        public int? SizeEstimateFieldId { get; private set; }

        public int? FeatureOwnerFieldId { get; private set; }

        public Guid ConcurrencyToken { get; private set; }

        public LevelId Level => LevelId.FromNumber(LevelKey);

        public LevelDefaults Values
            => new(ParentSources, new EstimationBundle(EstimationFieldId, EstimationUnit, UseNonNumericEstimation, EstimationCategoryValues), DependencyFieldId, SizeEstimateFieldId, FeatureOwnerFieldId);

        /// <summary>Takes the given values; the version moves only when they differ from what is stored, so an unchanged save turns nobody's edit stale.</summary>
        internal void Hold(LevelDefaults values)
        {
            if (!Values.Equals(values))
            {
                Store(values);
            }
        }

        private void Store(LevelDefaults values)
        {
            ParentSources = values.ParentSources;
            EstimationFieldId = values.Estimation.AdditionalFieldDefinitionId;
            EstimationUnit = values.Estimation.Unit;
            UseNonNumericEstimation = values.Estimation.UseNonNumericEstimation;
            EstimationCategoryValues = [.. values.Estimation.CategoryValues];
            DependencyFieldId = values.DependencyFieldId;
            SizeEstimateFieldId = values.SizeEstimateFieldId;
            FeatureOwnerFieldId = values.FeatureOwnerFieldId;
            ConcurrencyToken = Guid.NewGuid();
        }
    }
}
