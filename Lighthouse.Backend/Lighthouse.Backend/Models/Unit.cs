using System.ComponentModel.DataAnnotations.Schema;

namespace Lighthouse.Backend.Models
{
    public abstract class Unit : IWorkItemQueryOwner, IConcurrencyTokenEntity
    {
        protected Unit(Models.LevelId level)
        {
            LevelId = level.Id;
        }

        /// <summary>The level the unit sits on. Its kind decides it when the unit is built, and nothing changes it later.</summary>
        public int LevelId { get; private set; }

        /// <summary>Puts the unit on the level it is created on; only its creation calls this, so a stored unit keeps its level.</summary>
        protected void PlaceOn(Models.LevelId level) => LevelId = level.Id;

        public int Id { get; set; }

        public Guid ConcurrencyToken { get; set; }

        public string Name { get; set; }

        public string DataRetrievalValue { get; set; } = string.Empty;

        public DateTime UpdateTime { get; set; }

        public abstract List<string> WorkItemTypes { get; set; }

        /// <summary>The item types this unit picked from the ones its connection maps to its level.</summary>
        public List<string> ItemTypeSubset { get; set; } = [];

        /// <summary>A unit on a tracker that needs item types and has none: it is not fetched, and keeps its data.</summary>
        public bool NeedsItemTypes { get; set; }

        /// <summary>The list this release last wrote into <see cref="WorkItemTypes"/>, so an edit by an older release can be told apart.</summary>
        public List<string> WorkItemTypesAsWritten { get; set; } = [];

        /// <summary>
        /// Reads only these types, already narrowed to its connection's list for its level. The previous release
        /// reads <see cref="WorkItemTypes"/>, so it is written the same list and stays able to fetch after a downgrade.
        /// </summary>
        public void ReadOnly(IReadOnlyList<string> types, bool needsItemTypes)
        {
            ItemTypeSubset = [.. types];
            WorkItemTypes = [.. types];
            WorkItemTypesAsWritten = [.. types];
            NeedsItemTypes = needsItemTypes;
        }

        /// <summary>
        /// The previous release writes only <see cref="WorkItemTypes"/>, so a list that no longer matches what this
        /// release last wrote there was changed by it.
        /// </summary>
        public bool AnOlderReleaseChangedItsTypes()
            => !WorkItemTypes.SequenceEqual(WorkItemTypesAsWritten, StringComparer.Ordinal);

        public bool ReadsExactly(IReadOnlyList<string> types, bool needsItemTypes)
            => NeedsItemTypes == needsItemTypes
                && ItemTypeSubset.SequenceEqual(types, StringComparer.Ordinal)
                && WorkItemTypes.SequenceEqual(types, StringComparer.Ordinal)
                && WorkItemTypesAsWritten.SequenceEqual(types, StringComparer.Ordinal);

        public List<string> ToDoStates { get; set; } = new List<string> { "New", "Proposed", "To Do" };

        public List<string> DoingStates { get; set; } = new List<string> { "Active", "Resolved", "In Progress", "Committed" };

        public List<string> DoneStates { get; set; } = new List<string> { "Done", "Closed" };

        public IEnumerable<string> AllStates => NormalisedStatesFor(ToDoStates)
            .Union(NormalisedStatesFor(DoingStates))
            .Union(NormalisedStatesFor(DoneStates));

        public IEnumerable<string> OpenStates => NormalisedStatesFor(ToDoStates)
            .Union(NormalisedStatesFor(DoingStates));

        public int ServiceLevelExpectationProbability { get; set; } = 0;

        public int ServiceLevelExpectationRange { get; set; } = 0;

        public int SystemWIPLimit { get; set; } = 0;

        public int WorkTrackingSystemConnectionId { get; set; }

        public List<string> WaitStates { get; set; } = [];

        public string? BlockedRuleSetJson { get; set; }

        public List<StateMapping> StateMappings { get; set; } = [];

        public List<CycleTimeDefinition> CycleTimeDefinitions { get; set; } = [];

        public abstract int DoneItemsCutoffDays { get; set; }

        public int StalenessThresholdDays { get; set; }

        public int BlockedStalenessThresholdDays { get; set; }

        /// <summary>The thresholds as stored, whatever days the rows hold.</summary>
        [NotMapped]
        public StalenessThresholds Staleness => StalenessThresholds.Stored(StalenessThresholdDays, BlockedStalenessThresholdDays);

        public void TakeStaleness(StalenessThresholds thresholds)
        {
            StalenessThresholdDays = thresholds.TimeInStateDays;
            BlockedStalenessThresholdDays = thresholds.BlockedDays;
        }

        /// <summary>Keeps the definitions trimmed; one this unit already holds keeps its id and a new one is numbered after the highest held.</summary>
        public void TakeCycleTimes(CycleTimeDefinitions cycleTimes)
        {
            var heldIds = CycleTimeDefinitions.Select(definition => definition.Id).ToHashSet();
            var nextId = heldIds.Count == 0 ? 1 : heldIds.Max() + 1;

            CycleTimeDefinitions = [.. cycleTimes.Items.Select(definition => new CycleTimeDefinition
            {
                Id = definition.Id > 0 && heldIds.Contains(definition.Id) ? definition.Id : nextId++,
                Name = definition.Name.Trim(),
                StartState = definition.StartState.Trim(),
                EndState = definition.EndState.Trim(),
            })];
        }

        public void TakeStateMappings(StateMappings mappings) => StateMappings = [.. mappings.Items];

        public DateTime? ProcessBehaviourChartBaselineStartDate { get; set; }

        public DateTime? ProcessBehaviourChartBaselineEndDate { get; set; }

        // The columns keep their old names so that renaming what the code reads costs no schema change.
        [Column("EstimationAdditionalFieldDefinitionId")]
        public int? OwnEstimationAdditionalFieldDefinitionId { get; private set; }

        [Column("EstimationUnit")]
        public string? OwnEstimationUnit { get; private set; }

        [Column("UseNonNumericEstimation")]
        public bool OwnUseNonNumericEstimation { get; private set; }

        [Column("EstimationCategoryValues")]
        public List<string> OwnEstimationCategoryValues { get; private set; } = [];

        private SettingSource storedEstimationSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource EstimationSource => storedEstimationSource;

        [NotMapped]
        public bool FollowsEstimationDefault => Estimation.FollowsTheDefault;

        /// <summary>The estimation this unit's pages read when its connection holds the given default: its own bundle, or the default while it follows.</summary>
        public EstimationBundle EstimationWith(EstimationBundle connectionDefault) => Estimation.ReadWith(connectionDefault);

        public void FollowEstimationDefault() => Estimation = StoredEstimation.FollowingTheDefault;

        /// <param name="bundle">A bundle without a field is a deliberate None: no estimation, whatever the default says.</param>
        public void OwnEstimation(EstimationBundle bundle) => Estimation = StoredEstimation.Owning(bundle);

        /// <summary>The Estimation Field this unit would hold as its own once the sent bundle is taken; null when it would follow, or own none.</summary>
        public int? EstimationOwnedOnceTaken(SettingSource? sentSource, EstimationBundle sentBundle, EstimationBundle connectionDefault)
            => Estimation.OwnedOnceTaking(sentSource, sentBundle, connectionDefault);

        public void TakeEstimationAsSent(SettingSource? sentSource, EstimationBundle sentBundle, EstimationBundle connectionDefault)
            => Estimation = Estimation.Taking(sentSource, sentBundle, connectionDefault);

        [NotMapped]
        private StoredEstimation Estimation
        {
            get => new(storedEstimationSource, new EstimationBundle(OwnEstimationAdditionalFieldDefinitionId, OwnEstimationUnit, OwnUseNonNumericEstimation, OwnEstimationCategoryValues));
            set
            {
                storedEstimationSource = value.Source;
                OwnEstimationAdditionalFieldDefinitionId = value.OwnBundle.AdditionalFieldDefinitionId;
                OwnEstimationUnit = value.OwnBundle.Unit;
                OwnUseNonNumericEstimation = value.OwnBundle.UseNonNumericEstimation;
                OwnEstimationCategoryValues = [.. value.OwnBundle.CategoryValues];
            }
        }

        // The column keeps its old name so that renaming what the code reads costs no schema change.
        [Column("ParentOverrideAdditionalFieldDefinitionId")]
        public int? OwnParentOverrideAdditionalFieldDefinitionId { get; private set; }

        // A new unit follows the connection's default.
        private SettingSource storedParentOverrideSource = SettingSource.ConnectionDefault;

        [NotMapped]
        public SettingSource ParentOverrideSource => storedParentOverrideSource;

        [NotMapped]
        public bool FollowsParentOverrideDefault => ParentOverride.FollowsTheDefault;

        /// <summary>The field this unit reads a parent from when its connection holds the given default; null means the tracker's own parent.</summary>
        public int? ParentOverrideWith(int? connectionDefault) => ParentOverride.ReadWith(connectionDefault);

        public void FollowParentOverrideDefault() => HoldParentOverride(StoredSetting.FollowingTheDefault);

        /// <summary>This unit's own list. Null while it follows, which is not the same as an empty list: a list always names at least one place.</summary>
        public ParentSources? ParentSources { get; private set; }

        /// <summary>The list becomes this unit's own, and the old column keeps what a build one release back can read of it.</summary>
        public void OwnParentSources(ParentSources list)
        {
            ParentOverride = StoredSetting.Owning(list.ToTheLegacyField());
            ParentSources = list;
        }

        /// <summary>The unit's own list while it owns one, else the given connection default, else the tracker's own parent alone.</summary>
        public ParentSources ParentSourcesWith(ParentSources? connectionDefault)
            => (FollowsParentOverrideDefault ? null : ParentSources)
                ?? connectionDefault
                ?? ParentSources.OnlyTheTrackersOwnParent;

        /// <summary>The additional fields this unit holds as its own settings, so a field in use can name who uses it; a setting that follows a default adds a null.</summary>
        public virtual IReadOnlyCollection<int?> OwnFieldIds() => [.. OwnParentSourceFieldIds(), OwnEstimationAdditionalFieldDefinitionId];

        protected IReadOnlyList<int> OwnParentSourceFieldIds() => ParentSources?.AdditionalFieldIds() ?? [];

        /// <param name="additionalFieldDefinitionId">Null is a deliberate None: the tracker's own parent, whatever the default says.</param>
        public void OwnParentOverride(int? additionalFieldDefinitionId) => HoldParentOverride(StoredSetting.Owning(additionalFieldDefinitionId));

        /// <summary>The field this unit would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? ParentOverrideOwnedOnceTaken(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => ParentOverride.OwnedOnceTaking(sentSource, sentField, connectionDefault);

        public void TakeParentOverrideAsSent(SettingSource? sentSource, int? sentField, int? connectionDefault)
            => HoldParentOverride(ParentOverride.Taking(sentSource, sentField, connectionDefault));

        /// <summary>Whether this unit reads the given connection default; false for every default its kind is not offered.</summary>
        public virtual bool FollowsConnectionDefault(ConnectionDefaultSetting setting) => false;

        [NotMapped]
        private StoredSetting ParentOverride
        {
            get => new(storedParentOverrideSource, OwnParentOverrideAdditionalFieldDefinitionId);
            set => (storedParentOverrideSource, OwnParentOverrideAdditionalFieldDefinitionId) = (value.Source, value.OwnValue);
        }

        // A field the list already answers with is an echo from a client that cannot see the list, so a richer
        // list survives it. The old field and the list are set side by side here, never through each other.
        private void HoldParentOverride(StoredSetting setting)
        {
            ParentOverride = setting;
            ParentSources = ParentSourcesInStepWith(setting);
        }

        private ParentSources? ParentSourcesInStepWith(StoredSetting setting)
        {
            if (setting.FollowsTheDefault)
            {
                return null;
            }

            return ParentSources is { } held && held.ToTheLegacyField() == setting.OwnValue
                ? held
                : ParentSources.FromTheLegacyField(setting.OwnValue);
        }

        /// <summary>The category of a raw tracker state, read through the unit's normaliser, so a list that still holds a group's name answers for the group's states too.</summary>
        public StateCategories MapStateToStateCategory(string state) => CategoryLists().CategoryOfRawState(state);

        /// <summary>This unit's To Do, Doing and Done lists, read against its mappings.</summary>
        public StateCategoryLists CategoryLists() => new(ToDoStates, DoingStates, DoneStates, StateMappings);

        /// <summary>The category's raw states as the charts show them: each state replaced by its mapping's name, the group at its first member's position.</summary>
        public List<string> DisplayStatesFor(StateCategories category) => CategoryLists().DisplayStatesFor(category);

        /// <summary>
        /// The category of a name an item or a stored transition carries: a raw state, or a mapping's name.
        /// A mapping is judged by the states of it that are listed; when they disagree, or none is listed, it is Unknown.
        /// </summary>
        public StateCategories CategoryOfDisplayName(string displayName) => CategoryLists().CategoryOfDisplayName(displayName);

        /// <summary>A stored or sent list with every mapping name replaced by the mapping's raw states, in order; a list of raw states passes through unchanged.</summary>
        public List<string> NormalisedStatesFor(IReadOnlyList<string> storedList) => CategoryLists().NormalisedStatesFor(storedList);

        /// <summary>Whether a list entry is a state of the tracker or stands for a mapping's states, judged against the list it sits in.</summary>
        public ListEntryKind ClassifyListEntry(IReadOnlyList<string> list, string entry) => CategoryLists().ClassifyListEntry(list, entry);

        public List<string> GetRawStatesForCategory(List<string> categoryStates) => CategoryLists().RawStatesOf(categoryStates);

        /// <summary>Whether both boundaries of a definition stand for a state of the workflow as the charts show it.</summary>
        public bool IsCycleTimeDefinitionValid(CycleTimeDefinition definition)
        {
            var lists = CategoryLists();
            var statesInOrder = lists.DisplayStatesInWorkflowOrder();

            return lists.WorkflowEntryFor(statesInOrder, definition.StartState) != null
                && lists.WorkflowEntryFor(statesInOrder, definition.EndState) != null;
        }

        public string MapRawStateToMappedName(string rawState) => CategoryLists().MapRawStateToMappedName(rawState);

        // A wait state may name a mapping or one of the states a mapping groups, while the chart rows carry the
        // mapping's name in place of its states, so the wait states are compared in the form the rows use.
        public List<string> WaitStatesAsDisplayed()
        {
            var lists = CategoryLists();
            return lists.RawStatesOf(WaitStates).Select(lists.MapRawStateToMappedName).ToList();
        }

        public void ResetUpdateTime()
        {
            UpdateTime = DateTime.MinValue;
        }

        public void RefreshUpdateTime(DateTime now)
        {
            UpdateTime = now;
        }
    }
}
