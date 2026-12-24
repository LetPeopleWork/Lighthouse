using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The metrics services are moving from a shared base class to parts they are handed. What the base class still
    /// gives them is listed here by name, and the list only gets shorter. What a service needs is named in its
    /// constructor, never fetched from the service provider, and one class alone decides how metrics are remembered.
    /// </summary>
    [TestFixture]
    public class MetricsServicesAreComposedArchUnitTest
    {
        private const string FlowMetricsApplication = @"^Lighthouse\.Backend\.Modules\.FlowMetrics\.Application(\.|$)";

        private const string FlowMetrics = @"^Lighthouse\.Backend\.Modules\.FlowMetrics(\.|$)";

        private static readonly string[] MembersLeftOnTheBaseClass =
        [
            "AsOfCacheKeyPart",
            "BuildArrivalsInfoDto",
            "BuildCycleTimeOutliers",
            "BuildCycleTimePercentilesInfoDto",
            "BuildCycleTimeProcessBehaviourChart",
            "BuildDailyRunChartProcessBehaviourChart",
            "BuildEstimationVsCycleTimeResponse",
            "BuildFeatureSizeEstimationResponse",
            "BuildFeatureSizePercentilesInfoDto",
            "BuildFeaturesWorkedOnInfoDto",
            "BuildPercentiles",
            "BuildPredictabilityScoreInfoDto",
            "BuildThroughputInfoDto",
            "BuildThroughputProcessBehaviourChart",
            "BuildTotalWorkItemAgeInfoDto",
            "BuildTotalWorkItemAgeProcessBehaviourChart",
            "BuildWipOverviewInfoDto",
            "Caches",
            "ClampPercentilesNonDecreasing",
            "Clock",
            "ClosedInDateRange",
            "ComputeAgeInStatePercentiles",
            "ComputeCumulativeStateTime",
            "ComputeCumulativeStateTimeItems",
            "ComputeFlowEfficiency",
            "CycleTimeItemSource`1",
            "CycleTimeMeasureCacheKeyPart",
            "DisplayStatesInOrder",
            "GenerateCreationRunChart",
            "GenerateStartedRunChart",
            "GenerateThroughput",
            "GenerateTotalWorkItemAgeByDay",
            "GenerateWorkInProgressByDay",
            "GetMultiItemForecastPredictabilityScore",
            "GroupTransitionsByItem",
            "InSizeChartWindow",
            "InfoMetric",
            "InvalidBaselineChart",
            "NamedCycleTimeDays",
            "NamedCycleTimeItem`1",
            "NamedCycleTimePopulation",
            "NamedCycleTimeWindow",
            "NamedCycleTimesBetween",
            "NamedValuesForItem",
            "NarrowToSelectedItems",
            "PercentilesOrNone",
            "ProjectCumulativeStateTimeCandidates",
            "ResolveBaseline",
            "ResolveBoundaryState",
            "ResolveStateAsOf",
            "ResolveValidNamedDefinitions",
            "ResolvedBaseline",
            "ScopedCumulativeStateOrder",
            "SelectionCacheSuffix",
        ];

        // It runs long after the request that asked for it, in a scope of its own, and takes its services from there.
        private static readonly string[] TypesThatFetchTheirOwnServices = [typeof(OverTimeFillTarget).FullName!];

        private static readonly string[] TypesThatUseTheProcessWideCache = [typeof(MetricsCache).FullName!];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(BaseMetricsService).Assembly));

        [Test]
        public void TheMetricsBaseClass_HoldsOnlyTheMembersStillOnTheList()
        {
            InlineBaseline.AssertMatches(
                MembersADerivedServiceCanUse(ProductionModule.Value.GetType(typeof(BaseMetricsService).FullName)),
                MembersLeftOnTheBaseClass,
                "Put it on a class of its own that the metrics services are handed, instead of on the base class.");
        }

        [Test]
        public void TheFlowMetricsApplication_IsHandedItsServices_InsteadOfFetchingThemFromTheServiceProvider()
        {
            InlineBaseline.AssertMatches(
                IlDependencies.DependentsIn(ProductionModule.Value, FlowMetricsApplication, type => type.FullName == typeof(IServiceProvider).FullName).Select(dependent => dependent.TypeName),
                TypesThatFetchTheirOwnServices,
                "Take the service it fetches as a constructor parameter.");
        }

        [Test]
        public void OnlyTheMetricsCache_ReadsOrWritesTheProcessWideCacheInFlowMetrics()
        {
            InlineBaseline.AssertMatches(
                TypesUsingAMemberOf(typeof(Cache<,>).FullName!),
                TypesThatUseTheProcessWideCache,
                "Take UnitMetricsCaches and ask it for the cache of the unit, so the metric is kept under its unit and for the lifetime of its level.");
        }

        private static IEnumerable<string> MembersADerivedServiceCanUse(TypeDefinition type)
            => type.Methods.Where(method => !method.IsPrivate && !method.IsConstructor && !method.IsGetter && !method.IsSetter).Select(method => method.Name)
                .Concat(type.Properties.Where(property => !property.GetMethod.IsPrivate).Select(property => property.Name))
                .Concat(type.Fields.Where(field => !field.IsPrivate).Select(field => field.Name))
                .Concat(type.NestedTypes.Where(nested => !nested.IsNestedPrivate).Select(nested => nested.Name))
                .GroupBy(name => name, StringComparer.Ordinal)
                .Select(overloads => overloads.Count() == 1 ? overloads.Key : $"{overloads.Key} ({overloads.Count()} overloads)");

        private static IEnumerable<string> TypesUsingAMemberOf(string owner)
            => ProductionModule.Value.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, FlowMetrics))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions).Any(instruction => IsAMemberOf(owner, instruction)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')));

        private static bool IsAMemberOf(string owner, Instruction instruction)
            => instruction.Operand is MethodReference called && called.DeclaringType.GetElementType().FullName == owner;

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}
