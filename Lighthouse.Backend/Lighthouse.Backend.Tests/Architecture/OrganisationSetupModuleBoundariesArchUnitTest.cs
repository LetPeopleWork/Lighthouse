using Lighthouse.Backend.Models;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Organisation set-up is a module with rules of its own, checked by the shared module rules and read from the compiled
    /// production assembly: every set-up type lives in its layer and none is left under Services; its Domain reaches only
    /// the shared kernel and the base library; its Application reaches no API, module adapter, data layer or EF Core
    /// except along the listed edges; and Tracker integration reaches set-up
    /// outside its Contracts only along the listed edges, none today. Every list is compared both ways and
    /// only shrinks: deleting an entry names it, and an entry with no edge is named for deletion. Where set-up's events may
    /// be constructed is checked with the open-host rules.
    /// </summary>
    [TestFixture]
    public class OrganisationSetupModuleBoundariesArchUnitTest
    {
        private static string SetUpDomain => @"^Lighthouse\.Backend\.Modules\.OrganisationSetup\.Domain(\.|$)";

        private static string SetUpApplication => @"^Lighthouse\.Backend\.Modules\.OrganisationSetup\.Application(\.|$)";

        private static string TrackerIntegrationModule => @"^Lighthouse\.Backend\.Modules\.TrackerIntegration(\.|$)";

        private static string TheLayersBelowAndTheDownstreamContexts =>
            @"^Lighthouse\.Backend\.API(\.|$)|^Lighthouse\.Backend\.Modules\.[^.]+\.Adapters(\.|$)|^Lighthouse\.Backend\.Data(\.|$)" +
            @"|^Microsoft\.EntityFrameworkCore(\.|$)";

        private static string AMadeUpEntry => "Lighthouse.Backend.Modules.OrganisationSetup.Application.AMadeUpService -> Lighthouse.Backend.API.AMadeUpController";

        private static readonly ModuleWording SetUpWording = new("Organisation set-up", "every context that builds on it, by namespace");

        // Generic and nested types are left out: the rule names top-level types.
        private static readonly Dictionary<string, string[]> TypesByLayer = new(StringComparer.Ordinal)
        {
            ["Lighthouse.Backend.Modules.OrganisationSetup.Domain"] = ["RecurringBlackoutRuleExtensions", "WeeklyRecurrence"],
            ["Lighthouse.Backend.Modules.OrganisationSetup.Application"] =
            [
                "AllowedFolders", "AppSettingService", "BlackoutPeriodService", "FeatureMovePlacement",
                "FeatureOrdering", "FeatureOrderingPolicyProvider", "IFeatureOrderingPolicyProvider",
                "FeatureRankingService", "IFeatureRankingService", "FeatureRankSeeder", "IFeatureRankSeeder",
                "RecurringBlackoutRuleService", "IRecurringBlackoutRuleService", "TerminologyService", "ITerminologyService",
            ],
            ["Lighthouse.Backend.Modules.OrganisationSetup.Contracts"] = ["IAllowedFolders", "IAppSettingService", "IBlackoutPeriodService", "IFeatureOrdering"],
            ["Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections"] =
            [
                "ChangedConnectionDefault", "ConnectionChangeOutcome", "ConnectionChanges", "ConnectionEdit", "ConnectionFollowers", "ConnectionLicence", "ConnectionSaveHandle", "ConnectionSaveOutcome", "ConnectionSaveService",
                "IConnectionSaveService", "ConnectionUsage", "FollowerGroup", "IWorkTrackingSystemConnectionUsage", "WorkTrackingSystemConnectionUsage",
                "DefaultsInASave", "ISentConnectionDefaults", "NamedField", "NewConnection", "OwnersMoved", "OwnerWords", "ParentSourcesChoice", "ParentSourcesMoved", "PendingDefault", "UpdatesQueued",
            ],
            ["Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures"] =
            [
                "DefaultOptionalFeatureApplier", "FeatureOrderingApplier", "IOptionalFeatureApplier", "OptionalFeatureApplierRegistry",
            ],
            ["Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl"] = ["ConnectionChangeFields", "ConnectionEditInput", "ConnectionPayload", "ConnectionRefusal", "ConnectionRefusalReason", "NewConnectionInput", "ConnectionUsageAnswer", "ConnectionUsageField", "ConnectionUsageLevelAnswer", "ConnectionUsageLoader", "UnitQuery", "UnitType",
                "ConnectionDefault", "ConnectionDefaultNames", "ConnectionDefaultsAnswer", "ConnectionDefaultsField", "ConnectionDefaultsLoader", "ConnectionEstimation", "ConnectionParentSource", "AdditionalField", "AdditionalFieldInput", "AdditionalFieldsEditInput", "AdditionalFieldsField", "AdditionalFieldsLoader", "AdditionalFieldsPayload", "SaveAdditionalFieldsField",
                "SaveWriteBackMappingsField", "WriteBackLevel", "WriteBackMapping", "WriteBackMappingInput", "WriteBackMappingsEditInput", "WriteBackMappingsField", "WriteBackMappingsLoader", "WriteBackMappingsPayload",
            ],
        };

        // Set-up's Application reaches no database type and no layer below it. The list only shrinks.
        private static readonly string[] EdgesOfTheApplicationBelowItOrIntoDownstreamContexts =
        [
        ];

        // Tracker integration reaches set-up's Contracts by right, so no edge into set-up's other code is allowed. The list only shrinks.
        private static readonly string[] EdgesOfTrackerIntegrationIntoSetUp =
        [
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        public enum ListedRule
        {
            ApplicationBelowItOrIntoDownstreamContexts,
            TrackerIntegrationIntoSetUp,
        }

        private static IEnumerable<string> Layers => TypesByLayer.Keys;

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [TestCaseSource(nameof(Layers))]
        public void EverySetUpType_LivesInItsLayer_AndNoneIsLeftUnderServices(string layer)
        {
            var verdict = ModuleRules.TypesLiveInTheirLayer(ProductionModule.Value, layer, TypesByLayer[layer]);

            ThenTheRuleHolds(verdict.Check, SetUpWording.Of($"layer {layer}"));
        }

        [Test]
        public void TheSetUpDomain_ReachesOnlyTheSharedKernelAndTheBaseLibrary()
        {
            var verdict = ModuleRules.DomainReachesOnlyTheKernelAndTheBaseLibrary(ProductionModule.Value, SetUpDomain);

            ThenTheRuleHolds(verdict.Check, SetUpWording.Of("Domain"));
        }

        [TestCase(ListedRule.ApplicationBelowItOrIntoDownstreamContexts)]
        [TestCase(ListedRule.TrackerIntegrationIntoSetUp)]
        public void AListedRule_MatchesWhatTheCompiledCodeReaches_InBothDirections(ListedRule rule)
        {
            var verdict = TheRule(rule, ListOf(rule));

            ThenTheRuleHolds(verdict.Check, rule.ToString());
        }

        [TestCase(ListedRule.ApplicationBelowItOrIntoDownstreamContexts)]
        [TestCase(ListedRule.TrackerIntegrationIntoSetUp)]
        public void AnEntryWithNoCompiledEdge_IsNamedForDeletion(ListedRule rule)
        {
            var verdict = TheRule(rule, [.. ListOf(rule), AMadeUpEntry]);

            ThenTheRuleFailsNaming(verdict.Check, AMadeUpEntry, $"the made-up entry on {rule}, which no compiled edge carries");
        }

        private static string[] ListOf(ListedRule rule) => rule switch
        {
            ListedRule.ApplicationBelowItOrIntoDownstreamContexts => EdgesOfTheApplicationBelowItOrIntoDownstreamContexts,
            ListedRule.TrackerIntegrationIntoSetUp => EdgesOfTrackerIntegrationIntoSetUp,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Every listed rule has a list."),
        };

        private static OutboundVerdict TheRule(ListedRule rule, IReadOnlyCollection<string> listed) => rule switch
        {
            ListedRule.ApplicationBelowItOrIntoDownstreamContexts => ModuleRules.OutboundEdges(
                ProductionModule.Value,
                SetUpApplication,
                TheLayersBelowAndTheDownstreamContexts,
                listed,
                $"Types in {SetUpWording.Of("Application")}, namespaces matching \"{SetUpApplication}\", should reach the API, module " +
                $"adapters, the data layer, EF Core and the contexts that build on set-up, namespaces matching \"{TheLayersBelowAndTheDownstreamContexts}\", " +
                "only through the listed edges, because set-up is the host those contexts read from: an edge back into them, or into storage " +
                "beside the repositories, ties set-up to what it serves. Ask through a port of set-up's own or a domain event instead; the list only shrinks."),
            ListedRule.TrackerIntegrationIntoSetUp => ModuleRules.OutboundEdges(
                ProductionModule.Value,
                TrackerIntegrationModule,
                ModuleRules.SetUpBehindItsContracts,
                listed,
                $"Types in Tracker integration, namespaces matching \"{TrackerIntegrationModule}\", should reach Organisation set-up outside its Contracts, " +
                $"namespaces matching \"{ModuleRules.SetUpBehindItsContracts}\", only through the listed edges, because Tracker integration translates what the " +
                "trackers send and builds on set-up only through its Contracts. Reach set-up through its Contracts or hand the value in from the caller instead; the list only shrinks."),
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Every listed rule has a check."),
        };

        private static void ThenTheRuleHolds(Action check, string subject)
            => Assert.DoesNotThrow(() => check(), $"{subject}: the rule above names what broke it and how to fix it.");

        private static void ThenTheRuleFailsNaming(Action check, string offender, string what)
        {
            var failure = Assert.Throws<AssertionException>(() => check(), $"The rule passed with {what}, so the list could grow or keep stale entries unseen. Compare the list both ways.");

            Assert.That(failure!.Message, Does.Contain(offender),
                $"The rule failed for {what} but did not name it, so a reader could not tell which entry to change. Name every differing entry.");
        }
    }
}
