using Lighthouse.Backend.Models;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public abstract class SettingsOwnerDtoBase
    {
        private bool parentOverrideFieldWasSent;

        protected SettingsOwnerDtoBase()
        {
        }

        protected SettingsOwnerDtoBase(WorkTrackingSystemOptionsOwner workTrackingSystemOptionsOwner)
        {
            Id = workTrackingSystemOptionsOwner.Id;
            Name = workTrackingSystemOptionsOwner.Name;
            DataRetrievalValue = workTrackingSystemOptionsOwner.DataRetrievalValue;
            WorkItemTypes = workTrackingSystemOptionsOwner.WorkItemTypes;
            NeedsItemTypes = workTrackingSystemOptionsOwner.NeedsItemTypes;
            ToDoStates = workTrackingSystemOptionsOwner.NormalisedStatesFor(workTrackingSystemOptionsOwner.ToDoStates);
            DoingStates = workTrackingSystemOptionsOwner.NormalisedStatesFor(workTrackingSystemOptionsOwner.DoingStates);
            DoneStates = workTrackingSystemOptionsOwner.NormalisedStatesFor(workTrackingSystemOptionsOwner.DoneStates);
            ToDoDisplayStates = workTrackingSystemOptionsOwner.DisplayStatesFor(StateCategories.ToDo);
            DoingDisplayStates = workTrackingSystemOptionsOwner.DisplayStatesFor(StateCategories.Doing);
            DoneDisplayStates = workTrackingSystemOptionsOwner.DisplayStatesFor(StateCategories.Done);
            WorkTrackingSystemConnectionId = workTrackingSystemOptionsOwner.WorkTrackingSystemConnectionId;
            ServiceLevelExpectationProbability = workTrackingSystemOptionsOwner.ServiceLevelExpectationProbability;
            ServiceLevelExpectationRange = workTrackingSystemOptionsOwner.ServiceLevelExpectationRange;
            SystemWIPLimit = workTrackingSystemOptionsOwner.SystemWIPLimit;
            BlockedRuleSetJson = workTrackingSystemOptionsOwner.BlockedRuleSetJson;
            WaitStates = workTrackingSystemOptionsOwner.WaitStates;
            var effectiveParentSources = workTrackingSystemOptionsOwner.TheEffectiveParentSources();
            ParentSources = ParentSourceEntryDto.ListOf(effectiveParentSources);
            ParentSourcesDefault = workTrackingSystemOptionsOwner.TheParentSourcesDefault() is { } parentSourcesDefault
                ? ParentSourceEntryDto.ListOf(parentSourcesDefault)
                : null;
            ParentOverrideAdditionalFieldDefinitionId = effectiveParentSources.ToTheLegacyField();
            ParentOverrideSource = workTrackingSystemOptionsOwner.ParentOverrideSource;
            ParentOverrideDefaultName = workTrackingSystemOptionsOwner.ParentOverrideDefaultName;
            WorkTrackingSystem = workTrackingSystemOptionsOwner.WorkTrackingSystemConnection?.WorkTrackingSystem;
            ProcessBehaviourChartBaselineStartDate = workTrackingSystemOptionsOwner.ProcessBehaviourChartBaselineStartDate;
            ProcessBehaviourChartBaselineEndDate = workTrackingSystemOptionsOwner.ProcessBehaviourChartBaselineEndDate;
            EstimationAdditionalFieldDefinitionId = workTrackingSystemOptionsOwner.EstimationAdditionalFieldDefinitionId;
            EstimationUnit = workTrackingSystemOptionsOwner.EstimationUnit;
            UseNonNumericEstimation = workTrackingSystemOptionsOwner.UseNonNumericEstimation;
            EstimationCategoryValues = [.. workTrackingSystemOptionsOwner.EstimationCategoryValues];
            EstimationSource = workTrackingSystemOptionsOwner.EstimationSource;
            EstimationDefaultName = workTrackingSystemOptionsOwner.EstimationDefaultName;
            StalenessThresholdDays = workTrackingSystemOptionsOwner.StalenessThresholdDays;
            BlockedStalenessThresholdDays = workTrackingSystemOptionsOwner.BlockedStalenessThresholdDays;
            StateMappings = workTrackingSystemOptionsOwner.StateMappings.Select(sm => new StateMappingDto(sm)).ToList();
            CycleTimeDefinitions = workTrackingSystemOptionsOwner.CycleTimeDefinitions
                .Select(definition => new CycleTimeDefinitionDto(definition, workTrackingSystemOptionsOwner.IsCycleTimeDefinitionValid(definition)))
                .ToList();
        }

        [JsonRequired]
        public int Id { get; set; }

        public string Name { get; set; }

        public string DataRetrievalValue { get; set; }

        public List<string> WorkItemTypes { get; set; } = [];

        /// <summary>Answered, never taken from a save: whether the unit reads no item types on a tracker that needs them.</summary>
        public bool NeedsItemTypes { get; }

        public List<string> ToDoStates { get; set; } = [];

        public List<string> DoingStates { get; set; } = [];

        public List<string> DoneStates { get; set; } = [];

        // Read-only on purpose: these show each group where the settings page lists it, while the raw lists
        // above stay what a client edits and sends back.
        public List<string> ToDoDisplayStates { get; } = [];

        public List<string> DoingDisplayStates { get; } = [];

        public List<string> DoneDisplayStates { get; } = [];

        public string? BlockedRuleSetJson { get; set; }

        public List<string> WaitStates { get; set; } = [];

        [JsonRequired]
        public int ServiceLevelExpectationProbability { get; set; }

        [JsonRequired]
        public int ServiceLevelExpectationRange { get; set; }

        [JsonRequired]
        public int WorkTrackingSystemConnectionId { get; set; }

        [JsonRequired]
        public int SystemWIPLimit { get; set; }

        /// <summary>The list this owner reads its parent from, whether its own or the one it follows; null on a save means none was sent.</summary>
        public List<ParentSourceEntryDto?>? ParentSources { get; set; }

        public List<ParentSourceEntryDto?>? ParentSourcesDefault { get; private set; }

        /// <summary>Deprecated: the first field of <see cref="ParentSources"/>, for clients that only know one field.</summary>
        public int? ParentOverrideAdditionalFieldDefinitionId
        {
            get;
            set
            {
                field = value;
                parentOverrideFieldWasSent = true;
            }
        }

        /// <summary>Whether this save names the old field at all, since an explicit null is a choice of None and an absent one is not.</summary>
        public bool ParentOverrideFieldWasSent() => parentOverrideFieldWasSent;

        [JsonConverter(typeof(JsonStringEnumConverter<SettingSource>))]
        public SettingSource? ParentOverrideSource { get; set; }

        public string? ParentOverrideDefaultName { get; private set; }

        public WorkTrackingSystems? WorkTrackingSystem { get; private set; }

        public DateTime? ProcessBehaviourChartBaselineStartDate { get; set; }

        public DateTime? ProcessBehaviourChartBaselineEndDate { get; set; }

        public int? EstimationAdditionalFieldDefinitionId { get; set; }

        public string? EstimationUnit { get; set; }

        public bool UseNonNumericEstimation { get; set; } = false;

        // A script may send an explicit null; that means no categories, not a refused save.
        public List<string>? EstimationCategoryValues { get; set; } = [];

        [JsonConverter(typeof(JsonStringEnumConverter<SettingSource>))]
        public SettingSource? EstimationSource { get; set; }

        public string? EstimationDefaultName { get; private set; }

        /// <summary>The four Estimation parts this save sends, as the one bundle they are followed or owned as.</summary>
        public EstimationBundle EstimationAsSent()
            => new(EstimationAdditionalFieldDefinitionId, EstimationUnit, UseNonNumericEstimation, EstimationCategoryValues ?? []);

        public List<StateMappingDto> StateMappings { get; set; } = [];

        /// <summary>The mappings this save sends, untrimmed, so a refusal can quote them as the user typed them.</summary>
        public List<StateMapping> StateMappingsAsSent()
            => [.. StateMappings.Select(mapping => new StateMapping { Name = mapping.Name, States = mapping.States })];

        /// <summary>The To Do, Doing and Done lists this save sends, read against the mappings it sends with them.</summary>
        public StateCategoryLists CategoryListsAsSent() => new(ToDoStates, DoingStates, DoneStates, StateMappingsAsSent());

        public List<CycleTimeDefinitionDto> CycleTimeDefinitions { get; set; } = [];

        public Guid? ConcurrencyToken { get; set; }

        [JsonRequired]
        public int StalenessThresholdDays { get; set; }

        [JsonRequired]
        public int BlockedStalenessThresholdDays { get; set; }

        public DataRetrievalSchemaDto? DataRetrievalSchema { get; set; }
    }
}