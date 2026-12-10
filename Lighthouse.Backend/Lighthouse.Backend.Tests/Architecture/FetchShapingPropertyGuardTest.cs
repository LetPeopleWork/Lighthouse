using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Domain;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The invariant this file exists for is not "the fingerprint is correct" — it is
    /// "nobody can add a fetch-shaping property without deciding, in writing, what it costs".
    ///
    /// Delta skips the whole of an unchanged record: it is not re-downloaded, not re-mapped, not
    /// re-derived. So the set the fingerprint has to cover is <b>what the query asks the tracker for
    /// UNION how the answer is read into the stored record</b>. Covering only what is reachable from
    /// <c>PrepareQuery</c> and the connector call sites is the first half only, and the first half
    /// misses state mappings, the connection's field definitions and the portfolio's owner/size field
    /// references — each of which changes every stored record while leaving the request identical.
    ///
    /// There are TWO consumers of the one property set, and they see different things:
    /// <list type="bullet">
    /// <item><b>The fingerprint</b> is computed at sync time from the entity and the connection it points
    /// at, so it sees everything below.</item>
    /// <item><b>The save-time decision</b> (<c>WorkItemRelatedSettingsChanged</c>) compares an entity
    /// against an incoming settings DTO, so it can only see properties the DTO carries. The
    /// connection-scoped rows are marked accordingly.</item>
    /// </list>
    ///
    /// ArchUnitNET constrains types and dependencies, not property membership, which is why this is a
    /// reflection assertion rather than an ArchUnit rule.
    /// </summary>
    [TestFixture]
    [Category("epic-5687-faster-updates")]
    [Category("slice-05")]
    public class FetchShapingPropertyGuardTest
    {
        private const string Because =
            "A fetch-shaping property that is neither registered nor excluded makes the "
            + "fingerprint drift silently, and a stale fingerprint means delta serves a stale result set "
            + "with every test green - wrong numbers, no error. If you are reading this because the test "
            + "went red: decide what the new property costs, then either add it to the fingerprint or add "
            + "it to the exclusion list below WITH the reason. Do not delete the row.";

        /// <summary>
        /// The surface the guard walks: every public settable property an operator can change on a query
        /// owner, plus the connection it points at - which the query owner only references, but whose
        /// field definitions and system decide what is asked for and what is stored.
        /// </summary>
        private static readonly Type[] TheSurfaceAnOperatorCanChange =
        [
            typeof(WorkTrackingSystemOptionsOwner),
            typeof(Team),
            typeof(Portfolio),
            typeof(WorkTrackingSystemConnection),
        ];

        /// <summary>
        /// Where the settings a Team or a Portfolio may inherit are answered. They are computed, so none of them can be
        /// set, but each is what a setting above comes to and has a cost of its own.
        /// </summary>
        private static readonly Type[] WhereTheInheritedSettingsAreAnswered =
        [
            typeof(UnitOnItsConnection),
            typeof(TeamOnItsConnection),
            typeof(PortfolioOnItsConnection),
        ];

        /// <summary>
        /// What a change to the property costs the next cycle. The point of the enum is that "nothing" is
        /// a decision somebody made, not a property nobody looked at.
        /// </summary>
        private enum Cost
        {
            /// <summary>In the fingerprint: a change makes the next cycle download the whole query.</summary>
            AFullDownload,

            /// <summary>In the fingerprint AND a save-time purge: the same reference id now means a different item.</summary>
            AFullDownloadAndAFreshStart,

            /// <summary>
            /// Not hashed under its own name: it reaches the fingerprint as the owner's effective value,
            /// which is registered, so a change to it moves the fingerprint exactly when that value moves.
            /// </summary>
            ThroughTheOwnersEffectiveValue,

            /// <summary>Excluded: a change costs nothing remote, for the recorded reason.</summary>
            Nothing,
        }

        private sealed record Decision(string Property, Cost Cost, string Why);

        /// <summary>
        /// One row per property of the four types above. The three <c>AFullDownload…</c> groups are the
        /// widened fingerprint set; everything else is an exclusion with its reason attached, which is
        /// the artefact this guard exists to keep honest.
        /// </summary>
        private static readonly Decision[] WhatEachPropertyCosts =
        [
            // --- What the query asks the tracker for (reachable from PrepareQuery) ---
            new("DataRetrievalValue", Cost.AFullDownload, "The query text itself."),
            new("WorkItemTypes", Cost.AFullDownload, "Narrows the query by type."),
            new("DoneItemsCutoffDays", Cost.AFullDownload,
                "Part of the query's resolved-cutoff clause. It shapes the result set today and triggers no purge - widening the window re-downloads, narrowing it leaves already-stored older items in place."),
            new("ToDoStates", Cost.AFullDownload,
                "Half of the query's state clause, and half of the state category stored against every record. AllStates is a UNION, so moving a state between columns leaves the query identical and re-categorises every record in it - which is why the three columns are registered separately rather than as AllStates."),
            new("DoingStates", Cost.AFullDownload, "See ToDoStates."),
            new("DoneStates", Cost.AFullDownload, "See ToDoStates."),

            // --- How the answer is read into the stored record (NOT reachable from PrepareQuery) ---
            new("StateMappings", Cost.AFullDownload,
                "MapRawStateToMappedName and MapStateToStateCategory both consult it, so it decides the State and StateCategory stored against every record. Moving a raw state from one mapping to another leaves AllStates identical and changes both."),
            new(nameof(WorkTrackingSystemOptionsOwner.ParentSources), Cost.AFullDownload,
                "Decides where the connectors read ParentReferenceId from and in which order, so it decides the whole parent hierarchy. It replaced the single override field here: that field only sees the first entry, so changing a later entry or the order would have re-read nothing. What is rendered is the list the owner resolves, its own or the connection's default, so a stored list counts only while the owner does not follow."),
            new("ParentOverrideAdditionalFieldDefinitionId", Cost.ThroughTheOwnersEffectiveValue,
                "The first field of the owner's effective ParentSources, kept for clients and a build one release back. The list says everything it says, so hashing it as well would add nothing."),
            new(nameof(WorkTrackingSystemOptionsOwner.OwnParentOverrideAdditionalFieldDefinitionId), Cost.ThroughTheOwnersEffectiveValue,
                "The owner's own old field, written side by side with its ParentSources, which reach the fingerprint only while the owner does not follow the connection's default."),
            new(nameof(WorkTrackingSystemConnection.ParentOverrideForTeams), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Team that follows it, as the default's ParentSourcesForTeams it moves, and of no Team that holds its own list."),
            new(nameof(WorkTrackingSystemConnection.ParentOverrideForPortfolios), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Portfolio that follows it, as the default's ParentSourcesForPortfolios it moves, and of no Portfolio that holds its own list."),
            new(nameof(WorkTrackingSystemConnection.ParentSourcesForTeams), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Team that follows it, as that Team's effective ParentSources, and of no Team that holds its own list."),
            new(nameof(WorkTrackingSystemConnection.ParentSourcesForPortfolios), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Portfolio that follows it, as that Portfolio's effective ParentSources, and of no Portfolio that holds its own list."),
            new(nameof(PortfolioOnItsConnection.FeatureOwnerAdditionalFieldDefinitionId), Cost.AFullDownload,
                "Read at sync time and stored as Feature.OwningTeam. Under delta an unchanged Feature is never re-derived, so the old owner survives the edit."),
            new(nameof(Portfolio.OwnFeatureOwnerAdditionalFieldDefinitionId), Cost.ThroughTheOwnersEffectiveValue,
                "The Portfolio's own choice, read through FeatureOwnerAdditionalFieldDefinitionId only while the Portfolio does not follow the connection's default."),
            new(nameof(WorkTrackingSystemConnection.FeatureOwnerFieldForPortfolios), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Portfolio that follows it, as that Portfolio's FeatureOwnerAdditionalFieldDefinitionId, and of no Portfolio that names its own field."),
            new(nameof(PortfolioOnItsConnection.SizeEstimateAdditionalFieldDefinitionId), Cost.AFullDownload,
                "Read at sync time and stored as Feature.EstimatedSize. Same mechanism as FeatureOwner."),
            new(nameof(Portfolio.OwnSizeEstimateAdditionalFieldDefinitionId), Cost.ThroughTheOwnersEffectiveValue,
                "The Portfolio's own choice, read through SizeEstimateAdditionalFieldDefinitionId only while the Portfolio does not follow the connection's default."),
            new(nameof(WorkTrackingSystemConnection.SizeEstimateFieldForPortfolios), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Portfolio that follows it, as that Portfolio's SizeEstimateAdditionalFieldDefinitionId, and of no Portfolio that names its own field."),
            new(nameof(PortfolioOnItsConnection.DependencyOverrideAdditionalFieldDefinitionId), Cost.AFullDownload,
                "Decides where the connector reads a Feature's dependencies from - a named field instead of the tracker's own link - so it decides the whole stored edge set. It also decides whether the relations request is made at all."),
            new(nameof(Portfolio.OwnDependencyOverrideAdditionalFieldDefinitionId), Cost.ThroughTheOwnersEffectiveValue,
                "The Portfolio's own choice, read through DependencyOverrideAdditionalFieldDefinitionId only while the Portfolio does not follow the connection's default."),
            new(nameof(WorkTrackingSystemConnection.DependencyFieldForPortfolios), Cost.ThroughTheOwnersEffectiveValue,
                "CONNECTION-SCOPED, and never in the connection's share: it reaches the fingerprint of each Portfolio that follows it, as that Portfolio's DependencyOverrideAdditionalFieldDefinitionId, and of no Portfolio that names its own field."),
            new(nameof(WorkTrackingSystemConnection.AdditionalFieldDefinitions), Cost.AFullDownload,
                "CONNECTION-SCOPED, so the save-time consumer cannot see it: a settings DTO carries no field definitions. Decides what is requested from the tracker AND what is stored in AdditionalFieldValues, for every entity on the connection."),
            new(nameof(WorkTrackingSystemConnection.WorkTrackingSystem), Cost.AFullDownload,
                "CONNECTION-SCOPED. Decides which connector answers the query at all, so it decides the shape of everything that comes back."),

            // --- The one edit that also discards what is stored ---
            new("WorkTrackingSystemConnectionId", Cost.AFullDownloadAndAFreshStart,
                "The same reference id on a different tracker is a DIFFERENT item, and SyncWorkItem updates the stored copy in place - so without a purge the old system's transition history silently becomes the new system's. This is the only edit removed = stored - fetched cannot reconcile, and therefore the only one that earns a purge."),

            // --- Excluded: identity and infrastructure ---
            new("Id", Cost.Nothing, "Identity, not a setting."),
            new("ConcurrencyToken", Cost.Nothing, "Optimistic-concurrency infrastructure."),
            new("Name", Cost.Nothing, "A label. It reaches the tracker only as the subject of a log line."),
            new("UpdateTime", Cost.Nothing, "Sync-owned, written by the cycle itself. In the fingerprint it would invalidate on every cycle."),
            new("FetchFingerprint", Cost.Nothing, "The fingerprint cannot hash itself."),
            new("WorkTrackingSystemConnection", Cost.Nothing, "The navigation property behind WorkTrackingSystemConnectionId; its own members are registered above."),
            new(nameof(WorkTrackingSystemConnection.AuthenticationMethodKey), Cost.Nothing,
                "CONNECTION-SCOPED credentials. Rotating a token changes who asks, never what is asked - and hashing it would make every credential rotation cost a full re-download of every entity on the connection."),
            new(nameof(WorkTrackingSystemConnection.Options), Cost.Nothing,
                "CONNECTION-SCOPED. Mostly credentials, by the same argument as AuthenticationMethodKey. NOTE: it also carries the instance URL, and re-pointing a connection at a different instance IS a fetch-shaping change - recorded as an upstream issue rather than decided here, because the fix is connection identity, not a hash."),
            new(nameof(WorkTrackingSystemConnection.WriteBackMappingDefinitions), Cost.Nothing, "Write-back is an outbound path; it shapes nothing that is fetched."),

            // --- Excluded: derived, or evaluated over the stored set every cycle ---
            new(nameof(WorkTrackingSystemOptionsOwner.ItemTypeSubset), Cost.Nothing,
                "Written together with WorkItemTypes, which holds the same list and is in the fingerprint."),
            new(nameof(WorkTrackingSystemOptionsOwner.WorkItemTypesAsWritten), Cost.Nothing,
                "A copy of the list last written, kept only to tell an older release's edit apart; never sent to a tracker."),
            new(nameof(WorkTrackingSystemOptionsOwner.NeedsItemTypes), Cost.Nothing,
                "A marked unit is not fetched at all, so it shapes no fetch; its stored data is kept."),
            new("AllStates", Cost.Nothing, "Derived from the three state columns and the mappings, all of which are registered."),
            new("OpenStates", Cost.Nothing, "Derived, as AllStates."),
            new(nameof(Portfolio.IgnoreDependencies), Cost.Nothing,
                "The reflex is to register it, because the dependency field beside it on the same form belongs here. It does not: setting dependencies aside changes nothing about what is asked for or what is stored, only whether the stored edges are acted on when read. Registering it would re-download the whole Portfolio every time somebody toggled a what-if."),
            new("StalenessThresholdDays", Cost.Nothing, "Evaluated over the WHOLE stored set every cycle, so a change takes effect on the next cycle without any download."),
            new("BlockedStalenessThresholdDays", Cost.Nothing, "As StalenessThresholdDays."),
            new("BlockedRuleSetJson", Cost.Nothing,
                "Free by design: it is evaluated over STORED data rather than remote data - so re-deriving it needs no remote call. NOTE: the delta loop currently only visits downloaded items, so a rule edit does not re-open spells for quiet ones. That gap is real and belongs in the derivation pass, not here: paying a full remote download to fix a local derivation is the wrong instrument. Recorded as an upstream issue."),
            new("WaitStates", Cost.Nothing, "Read only on the metrics path, per request."),
            new("CycleTimeDefinitions", Cost.Nothing, "Read only on the metrics path, per request."),
            new("ServiceLevelExpectationProbability", Cost.Nothing, "Read path."),
            new("ServiceLevelExpectationRange", Cost.Nothing, "Read path."),
            new("SystemWIPLimit", Cost.Nothing, "Read path."),
            new("ProcessBehaviourChartBaselineStartDate", Cost.Nothing, "Read path."),
            new("ProcessBehaviourChartBaselineEndDate", Cost.Nothing, "Read path."),
            new("EstimationAdditionalFieldDefinitionId", Cost.Nothing,
                "Read on the metrics path only (BaseMetricsService), and the underlying value is stored via AdditionalFieldValues - which the connection's field definitions already cover."),
            new("EstimationUnit", Cost.Nothing, "As EstimationAdditionalFieldDefinitionId."),
            new("UseNonNumericEstimation", Cost.Nothing, "As EstimationAdditionalFieldDefinitionId."),
            new("EstimationCategoryValues", Cost.Nothing, "As EstimationAdditionalFieldDefinitionId."),
            new(nameof(WorkTrackingSystemOptionsOwner.OwnEstimationAdditionalFieldDefinitionId), Cost.Nothing,
                "The owner's own Estimation bundle, read through EstimationAdditionalFieldDefinitionId only while the owner does not follow the connection's default; read path like it."),
            new(nameof(WorkTrackingSystemOptionsOwner.OwnEstimationUnit), Cost.Nothing, "As OwnEstimationAdditionalFieldDefinitionId."),
            new(nameof(WorkTrackingSystemOptionsOwner.OwnUseNonNumericEstimation), Cost.Nothing, "As OwnEstimationAdditionalFieldDefinitionId."),
            new(nameof(WorkTrackingSystemOptionsOwner.OwnEstimationCategoryValues), Cost.Nothing, "As OwnEstimationAdditionalFieldDefinitionId."),
            new(nameof(WorkTrackingSystemConnection.EstimationForTeams), Cost.Nothing,
                "CONNECTION-SCOPED: the Estimation bundle a following Team reads at page load, so changing it downloads nothing."),
            new(nameof(WorkTrackingSystemConnection.EstimationForPortfolios), Cost.Nothing, "As EstimationForTeams, for Portfolios."),
            new(nameof(WorkTrackingSystemConnection.EstimationFieldForTeams), Cost.Nothing, "Stored part of EstimationForTeams."),
            new(nameof(WorkTrackingSystemConnection.EstimationUnitForTeams), Cost.Nothing, "Stored part of EstimationForTeams."),
            new(nameof(WorkTrackingSystemConnection.UseNonNumericEstimationForTeams), Cost.Nothing, "Stored part of EstimationForTeams."),
            new(nameof(WorkTrackingSystemConnection.EstimationCategoryValuesForTeams), Cost.Nothing, "Stored part of EstimationForTeams."),
            new(nameof(WorkTrackingSystemConnection.EstimationFieldForPortfolios), Cost.Nothing, "Stored part of EstimationForPortfolios."),
            new(nameof(WorkTrackingSystemConnection.EstimationUnitForPortfolios), Cost.Nothing, "Stored part of EstimationForPortfolios."),
            new(nameof(WorkTrackingSystemConnection.UseNonNumericEstimationForPortfolios), Cost.Nothing, "Stored part of EstimationForPortfolios."),
            new(nameof(WorkTrackingSystemConnection.EstimationCategoryValuesForPortfolios), Cost.Nothing, "Stored part of EstimationForPortfolios."),

            // --- Excluded: what a unit on its connection is made of, and what it only shows ---
            new(nameof(UnitOnItsConnection.Unit), Cost.Nothing, "The Team or Portfolio itself; its own members are registered above."),
            new(nameof(UnitOnItsConnection.Connection), Cost.Nothing, "The connection itself; its own members are registered above."),
            new(nameof(TeamOnItsConnection.Team), Cost.Nothing, "As Unit."),
            new(nameof(PortfolioOnItsConnection.Portfolio), Cost.Nothing, "As Unit."),
            new(nameof(UnitOnItsConnection.EffectiveEstimation), Cost.Nothing, "As EstimationAdditionalFieldDefinitionId, which is a part of it."),
            new(nameof(UnitOnItsConnection.EstimationDefaultName), Cost.Nothing, "The name of a default, shown on the settings page."),
            new(nameof(UnitOnItsConnection.ParentOverrideDefaultName), Cost.Nothing, "As EstimationDefaultName."),
            new(nameof(PortfolioOnItsConnection.FeatureOwnerFieldDefaultName), Cost.Nothing, "As EstimationDefaultName."),
            new(nameof(PortfolioOnItsConnection.SizeEstimateFieldDefaultName), Cost.Nothing, "As EstimationDefaultName."),
            new(nameof(PortfolioOnItsConnection.DependencyFieldDefaultName), Cost.Nothing, "As EstimationDefaultName."),

            // --- Excluded: Team-only, all read path or forecast input ---
            new(nameof(Team.FeatureWIP), Cost.Nothing, "Forecast input."),
            new(nameof(Team.AutomaticallyAdjustFeatureWIP), Cost.Nothing, "Forecast input."),
            new(nameof(Team.UseFixedDatesForThroughput), Cost.Nothing, "Throughput window; read path."),
            new(nameof(Team.ThroughputHistory), Cost.Nothing, "Throughput window; read path."),
            new(nameof(Team.ThroughputHistoryStartDate), Cost.Nothing, "Throughput window; read path."),
            new(nameof(Team.ThroughputHistoryEndDate), Cost.Nothing, "Throughput window; read path."),
            new(nameof(Team.ForecastFilterRuleSetJson), Cost.Nothing, "Evaluated over the stored set on the forecast path."),
            new(nameof(Team.RefinementSettings), Cost.Nothing, "Picks which stored Work Items the Refinement tab lists; read path."),

            // --- Excluded: Portfolio-only derivations ---
            new(nameof(Portfolio.DefaultAmountOfWorkItemsPerFeature), Cost.Nothing, "Recomputed every cycle over the stored set."),
            new("InfersDefaultFeatureSize", Cost.Nothing, "Evaluated over the stored set every refresh cycle, like the default Feature size beside it; switching it changes nothing that is asked for or stored, only whether a childless Feature is sized by the default."),
            new(nameof(Portfolio.OverrideRealChildCountStates), Cost.Nothing, "Recomputed every cycle over the stored set."),
            new(nameof(Portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems), Cost.Nothing, "Recomputed every cycle."),
            new(nameof(Portfolio.PercentileHistoryInDays), Cost.Nothing, "Recomputed every cycle."),
            new(nameof(Portfolio.DefaultWorkItemPercentile), Cost.Nothing, "Recomputed every cycle."),
            new(nameof(Portfolio.OwningTeamId), Cost.Nothing, "Who owns the portfolio in Lighthouse; never sent to the tracker."),
            new(nameof(Portfolio.OwningTeam), Cost.Nothing, "Navigation property for OwningTeamId."),
            new(nameof(Portfolio.ForecastInputFingerprint), Cost.Nothing, "Written by the forecast run after the fetch, to tell whether the forecast must be recomputed; never sent to the tracker."),
        ];

        /// <summary>
        /// Stored collections, not settings: an operator cannot edit them, the sync writes them.
        /// Read-only navigation properties are skipped by the walk itself; a collection named here has its
        /// reason on the record rather than implied by an accessor check.
        /// </summary>
        private static readonly string[] WhatTheSyncOwnsRatherThanTheOperator =
        [];

        [Test]
        public void EveryPropertyThatShapesAFetchIsEitherInTheFingerprintOrExplicitlyExcluded()
        {
            var undecided = TheOperatorEditableSurface()
                .Where(property => !WhatEachPropertyCosts.Any(decision => decision.Property == property))
                .ToList();

            Assert.That(undecided, Is.Empty,
                "Undecided properties: " + string.Join(", ", undecided) + ". " + Because);
        }

        /// <summary>
        /// The other half of "one property set, two consumers". Without this, the guard protects the new
        /// fingerprint from drift while an older, shorter list sits one directory away in
        /// <c>WorkTrackingSystemOptionsOwnerExtensions</c> - which is the very drift the guard exists to
        /// prevent, reintroduced.
        /// </summary>
        [Test]
        public void TheSaveTimeDecisionAndTheFingerprintReadTheSamePropertySet()
        {
            var inTheFingerprint = WhatEachPropertyCosts
                .Where(decision => decision.Cost is Cost.AFullDownload or Cost.AFullDownloadAndAFreshStart)
                .Select(decision => decision.Property)
                .ToHashSet(StringComparer.Ordinal);

            var alsoAFreshStart = WhatEachPropertyCosts
                .Where(decision => decision.Cost == Cost.AFullDownloadAndAFreshStart)
                .Select(decision => decision.Property)
                .ToHashSet(StringComparer.Ordinal);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FetchFingerprint.RegisteredProperties.ToHashSet(StringComparer.Ordinal), Is.EquivalentTo(inTheFingerprint),
                    "The fingerprint and this file disagree about what shapes a fetch. One of them is wrong, and the "
                    + "one that is wrong is whichever was edited without reading the other. " + Because);

                Assert.That(FetchFingerprint.PropertiesThatAlsoCostAFreshStart.ToHashSet(StringComparer.Ordinal), Is.EquivalentTo(alsoAFreshStart),
                    "Only a connection change earns a purge, because it is the only edit that makes the same reference id a "
                    + "different item. Widening this set spends transition history to achieve what the next full cycle already "
                    + "achieves; narrowing it merges two trackers' work into one record. " + Because);
            }
        }

        /// <summary>
        /// How an operator changes each fetch-shaping property of a connection. A connection save decides
        /// whether to refresh its Teams and Portfolios from the connection's share of the fingerprint alone,
        /// so a connection property the share does not render would be saved and never acted on.
        /// </summary>
        private static readonly Dictionary<string, Action<WorkTrackingSystemConnection>> HowAnOperatorChangesEachConnectionProperty = new(StringComparer.Ordinal)
        {
            [nameof(WorkTrackingSystemConnection.AdditionalFieldDefinitions)] = connection => connection.AdditionalFieldDefinitions.Add(
                new AdditionalFieldDefinition { Id = 9, DisplayName = "Risk", Reference = "customfield_10009" }),
            [nameof(WorkTrackingSystemConnection.WorkTrackingSystem)] = connection => connection.WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
        };

        [Test]
        public void EveryFetchShapingPropertyOfTheConnectionIsRenderedByTheConnectionsShare()
        {
            var registeredOnTheConnection = FetchFingerprint.RegisteredProperties
                .Where(property => typeof(WorkTrackingSystemConnection).GetProperty(property, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is not null)
                .ToHashSet(StringComparer.Ordinal);

            var notRendered = HowAnOperatorChangesEachConnectionProperty
                .Where(edit => !MovesTheConnectionsShare(edit.Value))
                .Select(edit => edit.Key)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FetchFingerprint.ConnectionScopedProperties.ToHashSet(StringComparer.Ordinal), Is.EquivalentTo(registeredOnTheConnection),
                    "The connection's share and the registry disagree about which fetch-shaping properties live on the connection. " + Because);
                Assert.That(HowAnOperatorChangesEachConnectionProperty.Keys, Is.EquivalentTo(registeredOnTheConnection),
                    "Every fetch-shaping property of the connection needs an edit here, or nothing proves the connection's share reads it.");
                Assert.That(notRendered, Is.Empty,
                    "Changed on the connection without moving the connection's share: " + string.Join(", ", notRendered) + ". " + Because);
            }
        }

        private static bool MovesTheConnectionsShare(Action<WorkTrackingSystemConnection> anOperatorEdit)
        {
            var connection = new WorkTrackingSystemConnection { Id = 7, Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 1, DisplayName = "Owner", Reference = "customfield_10001" });
            var before = FetchFingerprint.ForConnection(connection);

            anOperatorEdit(connection);

            return FetchFingerprint.ForConnection(connection) != before;
        }

        /// <summary>
        /// Every property an operator can set, across the query owners and the connection they point at, and every
        /// setting that comes out of both.
        /// Write-ability is the filter: a computed property has no independent value to hash, and a
        /// sync-owned collection is not something anybody edits.
        /// </summary>
        private static List<string> TheOperatorEditableSurface()
            => [.. TheSurfaceAnOperatorCanChange
                .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(property => property.CanWrite || IsAnEditableCollection(property))
                .Concat(WhereTheInheritedSettingsAreAnswered.SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)))
                .Select(property => property.Name)
                .Where(name => !WhatTheSyncOwnsRatherThanTheOperator.Contains(name))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)];

        /// <summary>
        /// A get-only <c>List&lt;T&gt;</c> on a connection is still an operator-editable setting - the
        /// Connections screen adds to it in place. Excluding every get-only member would silently drop
        /// <c>AdditionalFieldDefinitions</c>, which is the single most consequential row in the table.
        /// </summary>
        private static bool IsAnEditableCollection(PropertyInfo property)
            => property.DeclaringType == typeof(WorkTrackingSystemConnection)
                && property.PropertyType.IsGenericType
                && property.PropertyType.GetGenericTypeDefinition() == typeof(List<>);
    }
}
