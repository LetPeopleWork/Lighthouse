using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Metrics are answered by classes with one subject each, for a unit on any level. There is no metrics service per
    /// level, no contract for one, and no base class they would share. What a class needs is named in its constructor,
    /// never fetched from the service provider, one class alone decides how metrics are remembered, and one class alone
    /// computes a metric.
    /// </summary>
    [TestFixture]
    public class MetricsServicesAreComposedArchUnitTest
    {
        private const string FlowMetricsApplication = @"^Lighthouse\.Backend\.Modules\.FlowMetrics\.Application(\.|$)";

        private const string FlowMetrics = @"^Lighthouse\.Backend\.Modules\.FlowMetrics(\.|$)";

        private const string Everywhere = ".*";

        // Written as names, because a type that does not exist cannot be referred to.
        private static readonly string[] FormerMetricsTypes =
        [
            "BaseMetricsService",
            "ITeamMetricsService",
            "IUpperUnitMetricsService",
            "TeamMetricsService",
            "UpperUnitMetricsService",
        ];

        // It runs long after the request that asked for it, in a scope of its own, and takes its services from there.
        private static readonly string[] TypesThatFetchTheirOwnServices = [typeof(OverTimeFillTarget).FullName!];

        private static readonly string[] TypesThatUseTheProcessWideCache = [typeof(MetricsCache).FullName!];

        private static readonly Type[] CalculatorsOfOneMetricsClass =
            [typeof(AgeInStateCalculator), typeof(CumulativeStateTimeCalculator), typeof(NamedCycleTimeCalculator), typeof(PredictabilityForecast)];

        // Next to UnitMetrics: the samples choose the items of a named Cycle Time for it; the items of each level are listed
        // with their named Cycle Times, and the throughput metrics of a leaf unit give the score with a chosen filter.
        private static readonly string[] CallersOfTheCalculators =
        [
            Calls<UnitMetrics>(typeof(AgeInStateCalculator)),
            Calls<UnitMetrics>(typeof(CumulativeStateTimeCalculator)),
            Calls<UnitMetrics>(typeof(NamedCycleTimeCalculator)),
            Calls<UnitMetrics>(typeof(PredictabilityForecast)),
            Calls<CycleTimeSamples>(typeof(NamedCycleTimeCalculator)),
            Calls<LeafUnitItems>(typeof(NamedCycleTimeCalculator)),
            Calls<LeafUnitThroughputMetrics>(typeof(PredictabilityForecast)),
            Calls<UpperUnitItems>(typeof(NamedCycleTimeCalculator)),
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(UnitMetricsCaches).Assembly));

        [Test]
        public void TheMetricsBaseClassAndTheServicesPerLevel_DoNotExist()
        {
            Assert.That(
                ProductionModule.Value.GetTypes().Where(type => FormerMetricsTypes.Contains(type.Name)).Select(type => type.FullName),
                Is.Empty,
                "A unit of any level is asked through one contract per subject. Ask the class that holds the rule, and hand what classes share to them as a class of its own.");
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
                TypesUsingAMemberOf(typeof(Cache<,>).FullName!, FlowMetrics),
                TypesThatUseTheProcessWideCache,
                "Take UnitMetricsCaches and ask it for the cache of the unit, so the metric is kept under its unit and for the lifetime of its level.");
        }

        [Test]
        public void OnlyUnitMetrics_CallsTheStateTimeCalculatorsAndTheForecastScore()
        {
            InlineBaseline.AssertMatches(
                CalculatorsOfOneMetricsClass.SelectMany(calculator => TypesUsingAMemberOf(calculator.FullName!, Everywhere)
                    .Where(caller => caller != calculator.FullName)
                    .Select(caller => $"{caller} calls {calculator.Name}")),
                CallersOfTheCalculators,
                "Ask IUnitMetrics for the metric, so that it is computed once and alike for a unit on any level.");
        }

        private static string Calls<TCaller>(Type calculator) => $"{typeof(TCaller).FullName} calls {calculator.Name}";

        private static IEnumerable<string> TypesUsingAMemberOf(string owner, string inNamespace)
            => ProductionModule.Value.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, inNamespace))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions).Any(instruction => IsAMemberOf(owner, instruction)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')));

        private static bool IsAMemberOf(string owner, Instruction instruction)
            => instruction.Operand is MethodReference called && called.DeclaringType.GetElementType().FullName == owner;

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}
