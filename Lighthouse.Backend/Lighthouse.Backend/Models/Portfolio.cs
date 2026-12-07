using System.ComponentModel.DataAnnotations.Schema;

namespace Lighthouse.Backend.Models
{
    public class Portfolio : WorkTrackingSystemOptionsOwner
    {
        public const int DefaultPercentileHistoryInDays = 90;

        public override List<string> WorkItemTypes { get; set; } = ["Epic"];

        /// <summary>The leaf units that hold work under this Portfolio's Features, each once, in the order the work lists them.</summary>
        public IReadOnlyList<int> LeafUnitIds => [.. Features.SelectMany(f => f.FeatureWork).Select(fw => fw.TeamId).Distinct()];

        public List<Team> Teams => GetTeams();

        public List<Feature> Features { get; } = [];

        public int DefaultAmountOfWorkItemsPerFeature { get; set; } = 25;

        public bool InfersDefaultFeatureSize { get; set; }

        public void StartOnConnection(WorkTrackingSystemConnection connection)
        {
            WorkTrackingSystemConnection = connection;
            InfersDefaultFeatureSize = connection.SizeEstimateFieldForPortfolios.HasValue;
        }

        public int? OwningTeamId { get; set; }

        public Team? OwningTeam { get; set; }

        /// <summary>The Additional Field a Feature's owning Team is read from, as this Portfolio answers it.</summary>
        [NotMapped]
        public int? FeatureOwnerAdditionalFieldDefinitionId => FeatureOwnerField.ReadWith(FeatureOwnerFieldConnectionDefault);

        [Column(nameof(FeatureOwnerAdditionalFieldDefinitionId))]
        public int? OwnFeatureOwnerAdditionalFieldDefinitionId { get; private set; }

        private SettingSource storedFeatureOwnerFieldSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource FeatureOwnerFieldSource => storedFeatureOwnerFieldSource;

        [NotMapped]
        public bool FollowsFeatureOwnerFieldDefault => FeatureOwnerField.FollowsTheDefault;

        /// <summary>The field the connection's default names, shown whichever source the Portfolio chose.</summary>
        [NotMapped]
        public string? FeatureOwnerFieldDefaultName => WorkTrackingSystemConnection?.DisplayNameOfField(FeatureOwnerFieldConnectionDefault);

        /// <summary>The Additional Field the connectors read a Feature's estimated size from, as this Portfolio answers it.</summary>
        [NotMapped]
        public int? SizeEstimateAdditionalFieldDefinitionId => SizeEstimateField.ReadWith(SizeEstimateFieldConnectionDefault);

        [Column(nameof(SizeEstimateAdditionalFieldDefinitionId))]
        public int? OwnSizeEstimateAdditionalFieldDefinitionId { get; private set; }

        private SettingSource storedSizeEstimateFieldSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource SizeEstimateFieldSource => storedSizeEstimateFieldSource;

        [NotMapped]
        public bool FollowsSizeEstimateFieldDefault => SizeEstimateField.FollowsTheDefault;

        /// <summary>The field the connection's default names, shown whichever source the Portfolio chose.</summary>
        [NotMapped]
        public string? SizeEstimateFieldDefaultName => WorkTrackingSystemConnection?.DisplayNameOfField(SizeEstimateFieldConnectionDefault);

        /// <summary>
        /// The Additional Field (or link type) the connectors read a Feature's dependencies from, as this Portfolio
        /// answers it: its own choice, or the connection's default while it follows. Null means the tracker's own link.
        /// </summary>
        [NotMapped]
        public int? DependencyOverrideAdditionalFieldDefinitionId => DependencyField.ReadWith(DependencyFieldConnectionDefault);

        // The column keeps its old name so that renaming what the code reads costs no schema change.
        [Column(nameof(DependencyOverrideAdditionalFieldDefinitionId))]
        public int? OwnDependencyOverrideAdditionalFieldDefinitionId { get; private set; }

        private SettingSource storedDependencyFieldSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource DependencyFieldSource => storedDependencyFieldSource;

        [NotMapped]
        public bool FollowsDependencyFieldDefault => DependencyField.FollowsTheDefault;

        /// <summary>The field or link the connection's default names, shown whichever source the Portfolio chose.</summary>
        [NotMapped]
        public string? DependencyFieldDefaultName => WorkTrackingSystemConnection?.DisplayNameOfField(DependencyFieldConnectionDefault);

        public bool IgnoreDependencies { get; set; }

        public bool UsePercentileToCalculateDefaultAmountOfWorkItems { get; set; }

        public int? PercentileHistoryInDays { get; set; } = DefaultPercentileHistoryInDays;

        public int DefaultWorkItemPercentile { get; set; } = 85;

        public override int DoneItemsCutoffDays { get; set; } = 365;

        public override int StalenessThresholdDays { get; set; }

        public override int BlockedStalenessThresholdDays { get; set; }

        public List<string> OverrideRealChildCountStates { get; set; } = [];

        /// <summary>
        /// A digest of everything the last forecast that ran to the end was computed from. When the next
        /// update finds the same inputs, the forecast it would compute is the one already stored. Null means
        /// nothing has been recorded, so the next update computes. Saving the whole Portfolio never writes it:
        /// only the forecast run records or forgets it, so an edit made in the meantime cannot put back a
        /// stale value.
        /// </summary>
        public string? ForecastInputFingerprint { get; set; }

        protected override int? ParentOverrideConnectionDefault => WorkTrackingSystemConnection?.ParentOverrideForPortfolios;

        protected override ParentSources? ParentSourcesConnectionDefault => WorkTrackingSystemConnection?.ParentSourcesForPortfolios;

        protected override EstimationBundle EstimationConnectionDefault => WorkTrackingSystemConnection?.EstimationForPortfolios ?? EstimationBundle.None;

        public override bool FollowsConnectionDefault(ConnectionDefaultSetting setting) => setting switch
        {
            ConnectionDefaultSetting.ParentOverrideForPortfolios => FollowsParentOverrideDefault,
            ConnectionDefaultSetting.DependencyFieldForPortfolios => FollowsDependencyFieldDefault,
            ConnectionDefaultSetting.SizeEstimateFieldForPortfolios => FollowsSizeEstimateFieldDefault,
            ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios => FollowsFeatureOwnerFieldDefault,
            ConnectionDefaultSetting.EstimationForPortfolios => FollowsEstimationDefault,
            _ => false,
        };

        public void FollowDependencyFieldDefault() => DependencyField = StoredSetting.FollowingTheDefault;

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: the tracker's own link, whatever the default says.</param>
        public void OwnDependencyField(int? additionalFieldDefinitionId) => DependencyField = StoredSetting.Owning(additionalFieldDefinitionId);

        /// <summary>The field this Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? DependencyFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => DependencyField.OwnedOnceTaking(sentSource, sentField, DependencyFieldConnectionDefault);

        public void TakeDependencyFieldAsSent(SettingSource? sentSource, int? sentField)
            => DependencyField = DependencyField.Taking(sentSource, sentField, DependencyFieldConnectionDefault);

        private int? DependencyFieldConnectionDefault => WorkTrackingSystemConnection?.DependencyFieldForPortfolios;

        public void FollowSizeEstimateFieldDefault() => SizeEstimateField = StoredSetting.FollowingTheDefault;

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: no size estimate is read, whatever the default says.</param>
        public void OwnSizeEstimateField(int? additionalFieldDefinitionId) => SizeEstimateField = StoredSetting.Owning(additionalFieldDefinitionId);

        /// <summary>The field this Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? SizeEstimateFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => SizeEstimateField.OwnedOnceTaking(sentSource, sentField, SizeEstimateFieldConnectionDefault);

        public void TakeSizeEstimateFieldAsSent(SettingSource? sentSource, int? sentField)
            => SizeEstimateField = SizeEstimateField.Taking(sentSource, sentField, SizeEstimateFieldConnectionDefault);

        private int? SizeEstimateFieldConnectionDefault => WorkTrackingSystemConnection?.SizeEstimateFieldForPortfolios;

        public void FollowFeatureOwnerFieldDefault() => FeatureOwnerField = StoredSetting.FollowingTheDefault;

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: no owner is read, whatever the default says.</param>
        public void OwnFeatureOwnerField(int? additionalFieldDefinitionId) => FeatureOwnerField = StoredSetting.Owning(additionalFieldDefinitionId);

        /// <summary>The field this Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? FeatureOwnerFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => FeatureOwnerField.OwnedOnceTaking(sentSource, sentField, FeatureOwnerFieldConnectionDefault);

        public void TakeFeatureOwnerFieldAsSent(SettingSource? sentSource, int? sentField)
            => FeatureOwnerField = FeatureOwnerField.Taking(sentSource, sentField, FeatureOwnerFieldConnectionDefault);

        private int? FeatureOwnerFieldConnectionDefault => WorkTrackingSystemConnection?.FeatureOwnerFieldForPortfolios;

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

        public void UpdateFeatures(IEnumerable<Feature> features)
        {
            Features.Clear();
            Features.AddRange(features);
        }

        public IEnumerable<Feature> GetFeaturesToExtrapolate()
        {
            if (!InfersDefaultFeatureSize)
            {
                return [];
            }

            return Features.Where(feature => feature.IsOpenWithoutChildWorkItems);
        }

        public override IReadOnlyCollection<int?> OwnFieldIds() => [
            .. OwnParentSourceFieldIds(),
            OwnDependencyOverrideAdditionalFieldDefinitionId,
            OwnSizeEstimateAdditionalFieldDefinitionId,
            OwnFeatureOwnerAdditionalFieldDefinitionId,
            OwnEstimationAdditionalFieldDefinitionId,
        ];

        /// <summary>The states come from the Portfolio's default-size guess in Work Items, which this Portfolio's own column only copies.</summary>
        public IEnumerable<Feature> GetFeaturesToOverrideWithDefaultSize(IReadOnlyCollection<string> overrideRealChildCountStates)
        {
            if (!InfersDefaultFeatureSize)
            {
                return [];
            }

            return Features.Where(f => overrideRealChildCountStates.Contains(f.State));
        }

        private List<Team> GetTeams() => Features
            .SelectMany(f => f.FeatureWork)
            .Select(fw => fw.Team)
            .Where(t => t != null)
            .DistinctBy(t => t.Id)
            .ToList();
    }
}
