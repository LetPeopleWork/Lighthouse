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

        protected SettingsOwnerDtoBase(UnitOnItsConnection unitOnItsConnection)
        {
            var unit = unitOnItsConnection.Unit;
            Id = unit.Id;
            Name = unit.Name;
            DataRetrievalValue = unit.DataRetrievalValue;
            WorkItemTypes = unit.WorkItemTypes;
            NeedsItemTypes = unit.NeedsItemTypes;
            ToDoStates = unit.NormalisedStatesFor(unit.ToDoStates);
            DoingStates = unit.NormalisedStatesFor(unit.DoingStates);
            DoneStates = unit.NormalisedStatesFor(unit.DoneStates);
            ToDoDisplayStates = unit.DisplayStatesFor(StateCategories.ToDo);
            DoingDisplayStates = unit.DisplayStatesFor(StateCategories.Doing);
            DoneDisplayStates = unit.DisplayStatesFor(StateCategories.Done);
            WorkTrackingSystemConnectionId = unit.WorkTrackingSystemConnectionId;
            ServiceLevelExpectationProbability = unit.ServiceLevelExpectationProbability;
            ServiceLevelExpectationRange = unit.ServiceLevelExpectationRange;
            SystemWIPLimit = unit.SystemWIPLimit;
            BlockedRuleSetJson = unit.BlockedRuleSetJson;
            WaitStates = unit.WaitStates;
            var effectiveParentSources = unitOnItsConnection.TheEffectiveParentSources();
            ParentSources = ParentSourceEntryDto.ListOf(effectiveParentSources);
            ParentSourcesDefault = unitOnItsConnection.TheParentSourcesDefault() is { } parentSourcesDefault
                ? ParentSourceEntryDto.ListOf(parentSourcesDefault)
                : null;
            ParentOverrideAdditionalFieldDefinitionId = effectiveParentSources.ToTheLegacyField();
            ParentOverrideSource = unit.ParentOverrideSource;
            ParentOverrideDefaultName = unitOnItsConnection.ParentOverrideDefaultName;
            WorkTrackingSystem = unitOnItsConnection.Connection.WorkTrackingSystem;
            ProcessBehaviourChartBaselineStartDate = unit.ProcessBehaviourChartBaselineStartDate;
            ProcessBehaviourChartBaselineEndDate = unit.ProcessBehaviourChartBaselineEndDate;
            EstimationAdditionalFieldDefinitionId = unitOnItsConnection.EstimationAdditionalFieldDefinitionId;
            EstimationUnit = unitOnItsConnection.EstimationUnit;
            UseNonNumericEstimation = unitOnItsConnection.UseNonNumericEstimation;
            EstimationCategoryValues = [.. unitOnItsConnection.EstimationCategoryValues];
            EstimationSource = unit.EstimationSource;
            EstimationDefaultName = unitOnItsConnection.EstimationDefaultName;
            StalenessThresholdDays = unit.StalenessThresholdDays;
            BlockedStalenessThresholdDays = unit.BlockedStalenessThresholdDays;
            StateMappings = unit.StateMappings.Select(sm => new StateMappingDto(sm)).ToList();
            CycleTimeDefinitions = unit.CycleTimeDefinitions
                .Select(definition => new CycleTimeDefinitionDto(definition, unit.IsCycleTimeDefinitionValid(definition)))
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

        /// <summary>The definitions this save sends, untrimmed, so a refusal can quote them as the user typed them.</summary>
        public List<CycleTimeDefinition> CycleTimeDefinitionsAsSent()
            => [.. CycleTimeDefinitions.Select(definition => new CycleTimeDefinition
            {
                Id = definition.Id,
                Name = definition.Name,
                StartState = definition.StartState,
                EndState = definition.EndState,
            })];

        public Guid? ConcurrencyToken { get; set; }

        [JsonRequired]
        public int StalenessThresholdDays { get; set; }

        [JsonRequired]
        public int BlockedStalenessThresholdDays { get; set; }

        public DataRetrievalSchemaDto? DataRetrievalSchema { get; set; }
    }
}