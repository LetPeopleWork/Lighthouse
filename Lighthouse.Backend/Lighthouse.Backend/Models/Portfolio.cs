using System.ComponentModel.DataAnnotations.Schema;

namespace Lighthouse.Backend.Models
{
    public class Portfolio : Unit
    {
        public Portfolio()
            : base(Models.LevelId.Portfolio)
        {
        }

        public const int DefaultPercentileHistoryInDays = 90;

        /// <summary>Puts this upper unit, not stored yet, on the upper level it is created on.</summary>
        public void PlaceOnUpperLevel(Models.LevelId level)
        {
            if (level.ToNumber() <= Models.LevelId.Team.ToNumber())
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"An upper unit sits above the leaf units, on level {Models.LevelId.Portfolio.ToNumber()} or higher, but level {level.ToNumber()} was given.");
            }

            PlaceOn(level);
        }

        public override List<string> WorkItemTypes { get; set; } = ["Epic"];

        public int DefaultAmountOfWorkItemsPerFeature { get; set; } = 25;

        public bool InfersDefaultFeatureSize { get; set; }

        /// <returns>Whether the size of a Feature is guessed from the start, which the connection decides.</returns>
        public bool StartOnConnection(WorkTrackingSystemConnection connection)
        {
            WorkTrackingSystemConnectionId = connection.Id;
            InfersDefaultFeatureSize = connection.SizeEstimateFieldForPortfolios.HasValue;
            return InfersDefaultFeatureSize;
        }

        public int? OwningTeamId { get; set; }

        public Team? OwningTeam { get; set; }

        [Column("FeatureOwnerAdditionalFieldDefinitionId")]
        public int? OwnFeatureOwnerAdditionalFieldDefinitionId { get; private set; }

        private SettingSource storedFeatureOwnerFieldSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource FeatureOwnerFieldSource => storedFeatureOwnerFieldSource;

        [NotMapped]
        public bool FollowsFeatureOwnerFieldDefault => FeatureOwnerField.FollowsTheDefault;

        [Column("SizeEstimateAdditionalFieldDefinitionId")]
        public int? OwnSizeEstimateAdditionalFieldDefinitionId { get; private set; }

        private SettingSource storedSizeEstimateFieldSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource SizeEstimateFieldSource => storedSizeEstimateFieldSource;

        [NotMapped]
        public bool FollowsSizeEstimateFieldDefault => SizeEstimateField.FollowsTheDefault;

        // The column keeps its old name so that renaming what the code reads costs no schema change.
        [Column("DependencyOverrideAdditionalFieldDefinitionId")]
        public int? OwnDependencyOverrideAdditionalFieldDefinitionId { get; private set; }

        private SettingSource storedDependencyFieldSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource DependencyFieldSource => storedDependencyFieldSource;

        [NotMapped]
        public bool FollowsDependencyFieldDefault => DependencyField.FollowsTheDefault;

        public bool IgnoreDependencies { get; set; }

        public bool UsePercentileToCalculateDefaultAmountOfWorkItems { get; set; }

        public int? PercentileHistoryInDays { get; set; } = DefaultPercentileHistoryInDays;

        public int DefaultWorkItemPercentile { get; set; } = 85;

        public override int DoneItemsCutoffDays { get; set; } = 365;

        public List<string> OverrideRealChildCountStates { get; set; } = [];

        /// <summary>
        /// The column the previous release kept the forecast input fingerprint in. Nothing reads or writes it any
        /// more: Forecasting keeps the fingerprint in a record of its own, which the upgrade filled from this column.
        /// </summary>
        public string? ForecastInputFingerprint { get; set; }

        public override bool FollowsConnectionDefault(ConnectionDefaultSetting setting) => setting switch
        {
            ConnectionDefaultSetting.ParentOverrideForPortfolios => FollowsParentOverrideDefault,
            ConnectionDefaultSetting.DependencyFieldForPortfolios => FollowsDependencyFieldDefault,
            ConnectionDefaultSetting.SizeEstimateFieldForPortfolios => FollowsSizeEstimateFieldDefault,
            ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios => FollowsFeatureOwnerFieldDefault,
            ConnectionDefaultSetting.EstimationForPortfolios => FollowsEstimationDefault,
            _ => false,
        };

        /// <summary>What this Portfolio reads when its connection holds the given default: its own choice, or the default while it follows.</summary>
        public int? DependencyFieldWith(int? connectionDefault) => DependencyField.ReadWith(connectionDefault);

        public void FollowDependencyFieldDefault() => DependencyField = StoredSetting.FollowingTheDefault;

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: the tracker's own link, whatever the default says.</param>
        public void OwnDependencyField(int? additionalFieldDefinitionId) => DependencyField = StoredSetting.Owning(additionalFieldDefinitionId);

        /// <summary>The field this Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? DependencyFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => DependencyField.OwnedOnceTaking(sentSource, sentField, connectionDefault);

        public void TakeDependencyFieldAsSent(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => DependencyField = DependencyField.Taking(sentSource, sentField, connectionDefault);

        /// <summary>What this Portfolio reads when its connection holds the given default: its own choice, or the default while it follows.</summary>
        public int? SizeEstimateFieldWith(int? connectionDefault) => SizeEstimateField.ReadWith(connectionDefault);

        public void FollowSizeEstimateFieldDefault() => SizeEstimateField = StoredSetting.FollowingTheDefault;

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: no size estimate is read, whatever the default says.</param>
        public void OwnSizeEstimateField(int? additionalFieldDefinitionId) => SizeEstimateField = StoredSetting.Owning(additionalFieldDefinitionId);

        /// <summary>The field this Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? SizeEstimateFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => SizeEstimateField.OwnedOnceTaking(sentSource, sentField, connectionDefault);

        public void TakeSizeEstimateFieldAsSent(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => SizeEstimateField = SizeEstimateField.Taking(sentSource, sentField, connectionDefault);

        /// <summary>What this Portfolio reads when its connection holds the given default: its own choice, or the default while it follows.</summary>
        public int? FeatureOwnerFieldWith(int? connectionDefault) => FeatureOwnerField.ReadWith(connectionDefault);

        public void FollowFeatureOwnerFieldDefault() => FeatureOwnerField = StoredSetting.FollowingTheDefault;

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: no owner is read, whatever the default says.</param>
        public void OwnFeatureOwnerField(int? additionalFieldDefinitionId) => FeatureOwnerField = StoredSetting.Owning(additionalFieldDefinitionId);

        /// <summary>The field this Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? FeatureOwnerFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => FeatureOwnerField.OwnedOnceTaking(sentSource, sentField, connectionDefault);

        public void TakeFeatureOwnerFieldAsSent(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => FeatureOwnerField = FeatureOwnerField.Taking(sentSource, sentField, connectionDefault);

        [NotMapped]
        private StoredSetting FeatureOwnerField
        {
            get => new(storedFeatureOwnerFieldSource, OwnFeatureOwnerAdditionalFieldDefinitionId);
            set => (storedFeatureOwnerFieldSource, OwnFeatureOwnerAdditionalFieldDefinitionId) = (value.Source, value.OwnValue);
        }

        [NotMapped]
        private StoredSetting SizeEstimateField
        {
            get => new(storedSizeEstimateFieldSource, OwnSizeEstimateAdditionalFieldDefinitionId);
            set => (storedSizeEstimateFieldSource, OwnSizeEstimateAdditionalFieldDefinitionId) = (value.Source, value.OwnValue);
        }

        [NotMapped]
        private StoredSetting DependencyField
        {
            get => new(storedDependencyFieldSource, OwnDependencyOverrideAdditionalFieldDefinitionId);
            set => (storedDependencyFieldSource, OwnDependencyOverrideAdditionalFieldDefinitionId) = (value.Source, value.OwnValue);
        }

        public override IReadOnlyCollection<int?> OwnFieldIds() => [
            .. OwnParentSourceFieldIds(),
            OwnDependencyOverrideAdditionalFieldDefinitionId,
            OwnSizeEstimateAdditionalFieldDefinitionId,
            OwnFeatureOwnerAdditionalFieldDefinitionId,
            OwnEstimationAdditionalFieldDefinitionId,
        ];
    }
}
