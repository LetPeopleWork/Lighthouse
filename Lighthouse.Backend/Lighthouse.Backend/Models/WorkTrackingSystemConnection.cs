using System.ComponentModel.DataAnnotations.Schema;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Models
{
    public class WorkTrackingSystemConnection : IConcurrencyTokenEntity
    {
        public int Id { get; set; }

        public Guid ConcurrencyToken { get; set; }

        public string Name { get; set; }

        public WorkTrackingSystems WorkTrackingSystem { get; set; }

        public string AuthenticationMethodKey { get; set; } = string.Empty;

        public List<WorkTrackingSystemConnectionOption> Options { get; } = [];

        public List<AdditionalFieldDefinition> AdditionalFieldDefinitions { get; } = [];

        public List<WriteBackMappingDefinition> WriteBackMappingDefinitions { get; } = [];

        /// <summary>The reasons the mappings of this connection cannot be saved, in order; empty when they are complete and unique.</summary>
        public IReadOnlyList<string> WriteBackMappingRefusals()
            => new WriteBackMappings(WriteBackMappingDefinitions).Refusals();

        /// <summary>Writing work items is needed only once write-back is set up on this connection.</summary>
        public WorkItemRights NeededWorkItemRights
            => WriteBackMappingDefinitions.Count > 0 ? WorkItemRights.ReadAndWrite : WorkItemRights.Read;

        /// <summary>The defaults every unit of the given level on this connection follows.</summary>
#pragma warning disable S2325 // Answers from this connection's stored level rows once they exist, so it stays an instance member.
        public LevelDefaults DefaultsFor(LevelId level) => LevelDefaults.Empty;
#pragma warning restore S2325

        /// <summary>Deprecated: the first field of <see cref="ParentSourcesForTeams"/>, kept for a build one release back.</summary>
        public int? ParentOverrideForTeams
        {
            get => parentOverrideForTeams;
            set => (ParentSourcesForTeams, parentOverrideForTeams) = (DefaultListInStepWith(value, ParentSourcesForTeams), value);
        }

        /// <summary>Deprecated: the first field of <see cref="ParentSourcesForPortfolios"/>, kept for a build one release back.</summary>
        public int? ParentOverrideForPortfolios
        {
            get => parentOverrideForPortfolios;
            set => (ParentSourcesForPortfolios, parentOverrideForPortfolios) = (DefaultListInStepWith(value, ParentSourcesForPortfolios), value);
        }

        private int? parentOverrideForTeams;

        private int? parentOverrideForPortfolios;

        /// <summary>The parent sources every Team on this connection reads while it follows the default. Null means no default is set.</summary>
        public ParentSources? ParentSourcesForTeams { get; private set; }

        /// <summary>The parent sources every Portfolio on this connection reads while it follows the default. Null means no default is set.</summary>
        public ParentSources? ParentSourcesForPortfolios { get; private set; }

        /// <param name="list">Null removes the default.</param>
        public void SetParentSourcesDefaultForTeams(ParentSources? list)
            => (ParentSourcesForTeams, parentOverrideForTeams) = (list, list?.ToTheLegacyField());

        /// <param name="list">Null removes the default.</param>
        public void SetParentSourcesDefaultForPortfolios(ParentSources? list)
            => (ParentSourcesForPortfolios, parentOverrideForPortfolios) = (list, list?.ToTheLegacyField());

        // A field the list already answers with is an echo from a client that cannot see the list. An empty
        // field that is no echo clears the default, which is not the same as a default of the own parent alone.
        private static ParentSources? DefaultListInStepWith(int? field, ParentSources? list)
        {
            if (list?.ToTheLegacyField() == field)
            {
                return list;
            }

            return field is null ? null : ParentSources.FromTheLegacyField(field);
        }

        /// <summary>The Dependency Field every Portfolio on this connection reads while it follows the default.</summary>
        public int? DependencyFieldForPortfolios { get; set; }

        /// <summary>The Size Estimate Field every Portfolio on this connection reads while it follows the default.</summary>
        public int? SizeEstimateFieldForPortfolios { get; set; }

        /// <summary>The Feature Owner Field every Portfolio on this connection reads while it follows the default.</summary>
        public int? FeatureOwnerFieldForPortfolios { get; set; }

        /// <summary>The estimation every Team on this connection reads while it follows the default.</summary>
        [NotMapped]
        public EstimationBundle EstimationForTeams
        {
            get => new(EstimationFieldForTeams, EstimationUnitForTeams, UseNonNumericEstimationForTeams, EstimationCategoryValuesForTeams);
            set => (EstimationFieldForTeams, EstimationUnitForTeams, UseNonNumericEstimationForTeams, EstimationCategoryValuesForTeams)
                = (value.AdditionalFieldDefinitionId, value.Unit, value.UseNonNumericEstimation, value.CategoryValues.ToList());
        }

        /// <summary>The estimation every Portfolio on this connection reads while it follows the default.</summary>
        [NotMapped]
        public EstimationBundle EstimationForPortfolios
        {
            get => new(EstimationFieldForPortfolios, EstimationUnitForPortfolios, UseNonNumericEstimationForPortfolios, EstimationCategoryValuesForPortfolios);
            set => (EstimationFieldForPortfolios, EstimationUnitForPortfolios, UseNonNumericEstimationForPortfolios, EstimationCategoryValuesForPortfolios)
                = (value.AdditionalFieldDefinitionId, value.Unit, value.UseNonNumericEstimation, value.CategoryValues.ToList());
        }

        public int? EstimationFieldForTeams { get; private set; }

        public string? EstimationUnitForTeams { get; private set; }

        public bool UseNonNumericEstimationForTeams { get; private set; }

        public List<string> EstimationCategoryValuesForTeams { get; private set; } = [];

        public int? EstimationFieldForPortfolios { get; private set; }

        public string? EstimationUnitForPortfolios { get; private set; }

        public bool UseNonNumericEstimationForPortfolios { get; private set; }

        public List<string> EstimationCategoryValuesForPortfolios { get; private set; } = [];

        /// <summary>The name an Additional Field of this connection shows; null when the id names none of them.</summary>
        public string? DisplayNameOfField(int? additionalFieldDefinitionId)
            => AdditionalFieldDefinitions.FirstOrDefault(field => field.Id == additionalFieldDefinitionId)?.DisplayName;

        // A field not stored yet carries no id of its own, so only a positive id can name one.
        public bool HoldsStoredField(int additionalFieldDefinitionId)
            => additionalFieldDefinitionId > 0 && AdditionalFieldDefinitions.Exists(field => field.Id == additionalFieldDefinitionId);

        /// <summary>
        /// Stores the predefined fields the tracker contributes: adds a missing row, and corrects the Reference of a
        /// stored one in place so its id stays what rules and defaults refer to. A predefined field is told apart by
        /// its display name alone, because a Reference that was resolved late would otherwise add a second row.
        /// </summary>
        /// <returns>Whether any stored row was added or changed.</returns>
        public bool RegisterPredefinedFields(IEnumerable<AdditionalFieldDefinition> wanted)
        {
            var changed = false;
            foreach (var predefined in wanted)
            {
                var existing = StoredPredefinedFieldNamed(predefined.DisplayName);
                if (existing is null)
                {
                    AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
                    {
                        DisplayName = predefined.DisplayName,
                        Reference = predefined.Reference,
                        IsPredefined = true,
                    });
                    changed = true;
                }
                else if (existing.Reference != predefined.Reference)
                {
                    existing.Reference = predefined.Reference;
                    changed = true;
                }
            }

            return changed;
        }

        /// <summary>
        /// The stored fields as a reader sees them: each predefined one carries the Reference the tracker resolves now.
        /// Copies, so showing them changes nothing stored; a predefined field with no stored row is not shown, because
        /// it would have no id to refer to.
        /// </summary>
        public IReadOnlyList<AdditionalFieldDefinition> AdditionalFieldsAsServed(IEnumerable<AdditionalFieldDefinition> wanted)
        {
            var resolved = wanted.ToList();
            return
            [
                .. AdditionalFieldDefinitions.Select(field => new AdditionalFieldDefinition
                {
                    Id = field.Id,
                    DisplayName = field.DisplayName,
                    Reference = field.IsPredefined ? ResolvedReferenceOf(field, resolved) : field.Reference,
                    IsPredefined = field.IsPredefined,
                    WorkTrackingSystemConnectionId = field.WorkTrackingSystemConnectionId,
                }),
            ];
        }

        private AdditionalFieldDefinition? StoredPredefinedFieldNamed(string displayName)
            => AdditionalFieldDefinitions.FirstOrDefault(field => field.IsPredefined && field.DisplayName == displayName);

        // The first stored row of a name is the one RegisterPredefinedFields keeps, so it is the one that follows the tracker.
        private string ResolvedReferenceOf(AdditionalFieldDefinition stored, List<AdditionalFieldDefinition> resolved)
            => ReferenceEquals(StoredPredefinedFieldNamed(stored.DisplayName), stored)
                ? resolved.FirstOrDefault(predefined => predefined.DisplayName == stored.DisplayName)?.Reference ?? stored.Reference
                : stored.Reference;

        public string GetWorkTrackingSystemConnectionOptionByKey(string key)
        {
            var workTrackingOption = Options.SingleOrDefault(x => x.Key == key);

            if (workTrackingOption == null)
            {
                throw new ArgumentException($"Key {key} not found in Work Tracking Options");
            }

            return workTrackingOption.Value;
        }

        public T? GetWorkTrackingSystemConnectionOptionByKey<T>(string key) where T : struct, IParsable<T>
        {
            var workTrackingOption = Options.SingleOrDefault(x => x.Key == key);
            if (workTrackingOption == null)
            {
                return null;
            }

            return T.TryParse(workTrackingOption.Value, null, out var result) ? result : null;
        }

        /// <summary>
        /// The same lookup for callers that have something to say about a missing option. The throwing
        /// version treats absence as a programming error, which it is on a path that has already been
        /// through the connection screen — but a connection read back from the database has whatever
        /// options its row happens to carry, and a validator asked about one of those owes the
        /// administrator the name of the field rather than a stack trace.
        /// </summary>
        public string? FindWorkTrackingSystemConnectionOptionByKey(string key)
            => Options.SingleOrDefault(option => option.Key == key)?.Value;
    }
}
