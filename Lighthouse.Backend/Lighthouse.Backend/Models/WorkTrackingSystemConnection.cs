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

        private readonly List<StoredLevelDefaults> defaultsByLevel = [];

        /// <summary>The defaults stored per level; a level without a row has none stored yet.</summary>
        public IReadOnlyList<StoredLevelDefaults> DefaultsByLevel => defaultsByLevel.AsReadOnly();

        /// <summary>Whether any level's defaults are stored on this connection.</summary>
        public bool HoldsLevelDefaults => defaultsByLevel.Count > 0;

        /// <summary>The defaults every unit of the given level on this connection follows; empty while none are stored for it.</summary>
        public LevelDefaults DefaultsFor(LevelId level) => StoredFor(level)?.Values ?? LevelDefaults.Empty;

        /// <summary>The version of the level's stored defaults, or null while none are stored for it.</summary>
        public Guid? VersionOfDefaultsOn(LevelId level) => StoredFor(level)?.ConcurrencyToken;

        /// <summary>Stores the level's defaults, adding its row when it has none, even when they are empty.</summary>
        public void HoldDefaultsOn(LevelId level, LevelDefaults values)
        {
            ArgumentNullException.ThrowIfNull(values);
            if (StoredFor(level) is { } stored)
            {
                stored.Hold(values);
                return;
            }

            defaultsByLevel.Add(new StoredLevelDefaults(level, values));
        }

        /// <summary>
        /// An admin's edit of one level's defaults. The Teams' and the Portfolios' defaults a build one release back
        /// reads are written in step for the two levels that keep their ids; a level above them has no such defaults.
        /// </summary>
        public void SetDefaultsOn(LevelId level, LevelDefaults values)
        {
            ArgumentNullException.ThrowIfNull(values);
            if (level == LevelId.Team)
            {
                (ParentSourcesForTeams, parentOverrideForTeams) = (values.ParentSources, values.ParentSources?.ToTheLegacyField());
                EstimationForTeams = values.Estimation;
            }

            if (level == LevelId.Portfolio)
            {
                (ParentSourcesForPortfolios, parentOverrideForPortfolios) = (values.ParentSources, values.ParentSources?.ToTheLegacyField());
                (dependencyFieldForPortfolios, sizeEstimateFieldForPortfolios, featureOwnerFieldForPortfolios)
                    = (values.DependencyFieldId, values.SizeEstimateFieldId, values.FeatureOwnerFieldId);
                EstimationForPortfolios = values.Estimation;
            }

            HoldDefaultsOn(level, values);
        }

        /// <summary>Drops the level's stored defaults, so a level that later takes its id starts with none.</summary>
        public void ForgetDefaultsOn(LevelId level) => defaultsByLevel.RemoveAll(stored => stored.Level == level);

        /// <summary>Drops every level's stored defaults, as if none had ever been stored.</summary>
        public void ForgetEveryLevelsDefaults() => defaultsByLevel.Clear();

        private StoredLevelDefaults? StoredFor(LevelId level) => defaultsByLevel.Find(stored => stored.Level == level);

        // The defaults per kind of unit are still saved by older clients and read by a build one release back, while
        // every unit reads its level. Each write of a kind default therefore moves the level its units sit on: the Teams'
        // the leaf level, the Portfolios' the level right above it, which always keep these two ids.
        private void KeepTheLeafLevelInStep()
            => HoldDefaultsOn(LevelId.Team, new LevelDefaults(ParentSourcesForTeams, EstimationForTeams, null, null, null));

        private void KeepTheLevelAboveInStep()
            => HoldDefaultsOn(
                LevelId.Portfolio,
                new LevelDefaults(ParentSourcesForPortfolios, EstimationForPortfolios, DependencyFieldForPortfolios, SizeEstimateFieldForPortfolios, FeatureOwnerFieldForPortfolios));

        /// <summary>Deprecated: the first field of <see cref="ParentSourcesForTeams"/>, kept for a build one release back.</summary>
        public int? ParentOverrideForTeams
        {
            get => parentOverrideForTeams;
            set
            {
                (ParentSourcesForTeams, parentOverrideForTeams) = (DefaultListInStepWith(value, ParentSourcesForTeams), value);
                KeepTheLeafLevelInStep();
            }
        }

        /// <summary>Deprecated: the first field of <see cref="ParentSourcesForPortfolios"/>, kept for a build one release back.</summary>
        public int? ParentOverrideForPortfolios
        {
            get => parentOverrideForPortfolios;
            set
            {
                (ParentSourcesForPortfolios, parentOverrideForPortfolios) = (DefaultListInStepWith(value, ParentSourcesForPortfolios), value);
                KeepTheLevelAboveInStep();
            }
        }

        private int? parentOverrideForTeams;

        private int? parentOverrideForPortfolios;

        /// <summary>The parent sources every Team on this connection reads while it follows the default. Null means no default is set.</summary>
        public ParentSources? ParentSourcesForTeams { get; private set; }

        /// <summary>The parent sources every Portfolio on this connection reads while it follows the default. Null means no default is set.</summary>
        public ParentSources? ParentSourcesForPortfolios { get; private set; }

        /// <param name="list">Null removes the default.</param>
        public void SetParentSourcesDefaultForTeams(ParentSources? list)
        {
            (ParentSourcesForTeams, parentOverrideForTeams) = (list, list?.ToTheLegacyField());
            KeepTheLeafLevelInStep();
        }

        /// <param name="list">Null removes the default.</param>
        public void SetParentSourcesDefaultForPortfolios(ParentSources? list)
        {
            (ParentSourcesForPortfolios, parentOverrideForPortfolios) = (list, list?.ToTheLegacyField());
            KeepTheLevelAboveInStep();
        }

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
        public int? DependencyFieldForPortfolios
        {
            get => dependencyFieldForPortfolios;
            set
            {
                dependencyFieldForPortfolios = value;
                KeepTheLevelAboveInStep();
            }
        }

        private int? dependencyFieldForPortfolios;

        /// <summary>The Size Estimate Field every Portfolio on this connection reads while it follows the default.</summary>
        public int? SizeEstimateFieldForPortfolios
        {
            get => sizeEstimateFieldForPortfolios;
            set
            {
                sizeEstimateFieldForPortfolios = value;
                KeepTheLevelAboveInStep();
            }
        }

        private int? sizeEstimateFieldForPortfolios;

        /// <summary>The Feature Owner Field every Portfolio on this connection reads while it follows the default.</summary>
        public int? FeatureOwnerFieldForPortfolios
        {
            get => featureOwnerFieldForPortfolios;
            set
            {
                featureOwnerFieldForPortfolios = value;
                KeepTheLevelAboveInStep();
            }
        }

        private int? featureOwnerFieldForPortfolios;

        /// <summary>The estimation every Team on this connection reads while it follows the default.</summary>
        [NotMapped]
        public EstimationBundle EstimationForTeams
        {
            get => new(EstimationFieldForTeams, EstimationUnitForTeams, UseNonNumericEstimationForTeams, EstimationCategoryValuesForTeams);
            set
            {
                (EstimationFieldForTeams, EstimationUnitForTeams, UseNonNumericEstimationForTeams, EstimationCategoryValuesForTeams)
                    = (value.AdditionalFieldDefinitionId, value.Unit, value.UseNonNumericEstimation, value.CategoryValues.ToList());
                KeepTheLeafLevelInStep();
            }
        }

        /// <summary>The estimation every Portfolio on this connection reads while it follows the default.</summary>
        [NotMapped]
        public EstimationBundle EstimationForPortfolios
        {
            get => new(EstimationFieldForPortfolios, EstimationUnitForPortfolios, UseNonNumericEstimationForPortfolios, EstimationCategoryValuesForPortfolios);
            set
            {
                (EstimationFieldForPortfolios, EstimationUnitForPortfolios, UseNonNumericEstimationForPortfolios, EstimationCategoryValuesForPortfolios)
                    = (value.AdditionalFieldDefinitionId, value.Unit, value.UseNonNumericEstimation, value.CategoryValues.ToList());
                KeepTheLevelAboveInStep();
            }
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
        /// Takes the name, the sign-in method and the settings of a save. A plain setting that was not sent is removed,
        /// which is how a setting of the former sign-in method leaves. A stored secret stays when it is not sent or is
        /// sent without a value, because no caller can read it and send it back. Whether a stored setting is secret or
        /// optional never changes.
        /// </summary>
        public void ChangeSettings(string name, string authenticationMethodKey, IReadOnlyCollection<WorkTrackingSystemConnectionOption> sent)
        {
            Name = name;
            AuthenticationMethodKey = authenticationMethodKey;

            var sentKeys = sent.Select(option => option.Key).ToHashSet();
            Options.RemoveAll(option => !option.IsSecret && !sentKeys.Contains(option.Key));

            foreach (var option in sent)
            {
                AddOrOverwrite(option);
            }
        }

        private void AddOrOverwrite(WorkTrackingSystemConnectionOption sent)
        {
            var stored = Options.SingleOrDefault(option => option.Key == sent.Key);
            if (stored is null)
            {
                Options.Add(sent);
                return;
            }

            if (stored.IsSecret && string.IsNullOrEmpty(sent.Value))
            {
                return;
            }

            stored.Value = sent.Value;
        }

        /// <summary>
        /// Makes the admin's own fields match the wanted list: a stored one keeps its id and takes the wanted name and
        /// reference, one not stored is added, and one not listed is removed. A predefined field is never removed or
        /// changed, because the tracker supplies it and a save that leaves it out must keep it. An added field is the
        /// admin's own under an id of the connection's choosing, whatever the sender claims.
        /// </summary>
        public void ChangeAdditionalFields(IReadOnlyCollection<AdditionalFieldDefinition> wanted)
        {
            var storedById = AdditionalFieldDefinitions.ToDictionary(field => field.Id);
            var listedIds = wanted.Where(field => field.Id != 0).Select(field => field.Id).ToHashSet();

            AdditionalFieldDefinitions.RemoveAll(field => !field.IsPredefined && !listedIds.Contains(field.Id));

            foreach (var field in wanted)
            {
                if (field.Id == 0 || !storedById.TryGetValue(field.Id, out var stored))
                {
                    field.Id = 0;
                    field.IsPredefined = false;
                    AdditionalFieldDefinitions.Add(field);
                }
                else if (!stored.IsPredefined)
                {
                    stored.DisplayName = field.DisplayName;
                    stored.Reference = field.Reference;
                }
            }
        }

        /// <summary>
        /// A copy that is not tracked, holding what this connection would hold after the wanted list is merged, so the
        /// tracker can be asked about it without anything it saves persisting half a change.
        /// </summary>
        public WorkTrackingSystemConnection CopyWithAdditionalFields(IReadOnlyCollection<AdditionalFieldDefinition> wanted)
        {
            var copy = CopyOfTheSignIn();
            copy.AdditionalFieldDefinitions.AddRange(AdditionalFieldDefinitions.Select(field => field.Copy()));
            copy.ChangeAdditionalFields(wanted.Select(field => field.Copy()).ToList());
            return copy;
        }

        /// <summary>
        /// A copy that is not tracked, holding which tracker the connection asks and what it signs in with.
        /// </summary>
        public WorkTrackingSystemConnection CopyOfTheSignIn()
        {
            var copy = new WorkTrackingSystemConnection
            {
                Id = Id,
                Name = Name,
                WorkTrackingSystem = WorkTrackingSystem,
                AuthenticationMethodKey = AuthenticationMethodKey,
            };
            copy.Options.AddRange(Options.Select(option => new WorkTrackingSystemConnectionOption
            {
                Key = option.Key,
                Value = option.Value,
                IsSecret = option.IsSecret,
                IsOptional = option.IsOptional,
                WorkTrackingSystemConnectionId = option.WorkTrackingSystemConnectionId,
            }));
            return copy;
        }

        /// <summary>
        /// Whether the wanted list of one scope holds anything its stored mappings do not: a mapping of its own for
        /// every entry, equal in all it writes. Removing is not a change of this kind.
        /// </summary>
        public bool AddsOrChangesWriteBackMappings(WriteBackAppliesTo appliesTo, IReadOnlyCollection<WriteBackMappingDefinition> wanted)
        {
            var notTaken = WriteBackMappingDefinitions.Where(mapping => mapping.AppliesTo == appliesTo).ToDictionary(mapping => mapping.Id);

            return !wanted.All(mapping => notTaken.Remove(mapping.Id, out var stored) && WritesTheSame(stored, mapping));
        }

        private static bool WritesTheSame(WriteBackMappingDefinition stored, WriteBackMappingDefinition wanted)
            => stored.ValueSource == wanted.ValueSource
                && stored.AdditionalFieldDefinitionId == wanted.AdditionalFieldDefinitionId
                && stored.TargetValueType == wanted.TargetValueType
                && stored.DateFormat == wanted.DateFormat;

        /// <summary>
        /// The wanted targets the tracker supplies itself or the connection does not hold. A mapping naming no field, or
        /// a field not stored yet, is refused with the other mappings.
        /// </summary>
        public IReadOnlyList<string> WriteBackTargetRefusals(IReadOnlyCollection<WriteBackMappingDefinition> wanted)
        {
            var refusals = new List<string>();

            foreach (var fieldId in wanted.Select(mapping => mapping.AdditionalFieldDefinitionId).OfType<int>().Where(id => id > 0).Distinct())
            {
                var field = AdditionalFieldDefinitions.Find(candidate => candidate.Id == fieldId);
                if (field is null)
                {
                    refusals.Add(WriteBackMappings.UnknownTarget(fieldId));
                }
                else if (field.IsPredefined)
                {
                    refusals.Add($"The field '{field.DisplayName}' is supplied by the work tracking system, so nothing can be written into it.");
                }
            }

            return refusals;
        }

        /// <summary>
        /// Makes all write-back mappings match the wanted list: a stored one is updated, any other is added as new, and
        /// one not listed is removed. A predefined field is supplied by the tracker, so a mapping onto one is left out.
        /// </summary>
        public void ReplaceWriteBackMappings(IReadOnlyCollection<WriteBackMappingDefinition> wanted)
        {
            Merge(WriteBackMappingDefinitions.ToList(), OnFieldsTheTrackerDoesNotSupply(wanted));
        }

        /// <summary>
        /// Does the same for the mappings of one scope only: every wanted one belongs to it, the others stay as they are.
        /// </summary>
        public void ReplaceWriteBackMappingsOf(WriteBackAppliesTo appliesTo, IReadOnlyCollection<WriteBackMappingDefinition> wanted)
        {
            var replaced = WriteBackMappingDefinitions.Where(mapping => mapping.AppliesTo == appliesTo).ToList();
            var kept = OnFieldsTheTrackerDoesNotSupply(wanted);

            foreach (var mapping in kept)
            {
                mapping.AppliesTo = appliesTo;
            }

            Merge(replaced, kept);
        }

        private List<WriteBackMappingDefinition> OnFieldsTheTrackerDoesNotSupply(IReadOnlyCollection<WriteBackMappingDefinition> mappings)
        {
            var predefinedFieldIds = AdditionalFieldDefinitions.Where(field => field.IsPredefined).Select(field => field.Id).ToHashSet();

            return mappings
                .Where(mapping => mapping.AdditionalFieldDefinitionId is not { } fieldId || !predefinedFieldIds.Contains(fieldId))
                .ToList();
        }

        private void Merge(IReadOnlyCollection<WriteBackMappingDefinition> replaced, IReadOnlyCollection<WriteBackMappingDefinition> wanted)
        {
            var replacedById = replaced.ToDictionary(mapping => mapping.Id);
            var listedIds = wanted.Select(mapping => mapping.Id).ToHashSet();

            WriteBackMappingDefinitions.RemoveAll(mapping => replacedById.ContainsKey(mapping.Id) && !listedIds.Contains(mapping.Id));

            foreach (var mapping in wanted)
            {
                if (replacedById.TryGetValue(mapping.Id, out var stored))
                {
                    Update(stored, mapping);
                }
                else
                {
                    mapping.Id = 0;
                    WriteBackMappingDefinitions.Add(mapping);
                }
            }
        }

        // A field saved in the same request has no id yet, so the mapping is linked to the field object and keeps its
        // stored field id: clearing that as well would leave the database layer unsure which change to apply.
        private static void Update(WriteBackMappingDefinition stored, WriteBackMappingDefinition wanted)
        {
            stored.ValueSource = wanted.ValueSource;
            stored.AppliesTo = wanted.AppliesTo;
            stored.TargetValueType = wanted.TargetValueType;
            stored.DateFormat = wanted.DateFormat;

            if (wanted.AdditionalFieldDefinition is { } newField)
            {
                stored.AdditionalFieldDefinition = newField;
            }
            else
            {
                stored.AdditionalFieldDefinitionId = wanted.AdditionalFieldDefinitionId;
            }
        }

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
                .. AdditionalFieldDefinitions.Select(field =>
                {
                    var served = field.Copy();
                    served.Reference = ResolvedReferenceOf(field, resolved);
                    return served;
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
