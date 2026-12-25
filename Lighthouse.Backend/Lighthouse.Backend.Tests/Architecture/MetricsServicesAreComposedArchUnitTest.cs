using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The metrics services are handed the parts they need; the base class they once shared is gone. What a service
    /// needs is named in its constructor, never fetched from the service provider, and one class alone decides how
    /// metrics are remembered.
    /// </summary>
    [TestFixture]
    public class MetricsServicesAreComposedArchUnitTest
    {
        private const string FlowMetricsApplication = @"^Lighthouse\.Backend\.Modules\.FlowMetrics\.Application(\.|$)";

        private const string FlowMetrics = @"^Lighthouse\.Backend\.Modules\.FlowMetrics(\.|$)";

        private const string TheFormerBaseClass = "BaseMetricsService";

        // It runs long after the request that asked for it, in a scope of its own, and takes its services from there.
        private static readonly string[] TypesThatFetchTheirOwnServices = [typeof(OverTimeFillTarget).FullName!];

        private static readonly string[] TypesThatUseTheProcessWideCache = [typeof(MetricsCache).FullName!];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(UnitMetricsCaches).Assembly));

        [Test]
        public void TheMetricsBaseClass_DoesNotExist()
        {
            Assert.That(
                ProductionModule.Value.GetTypes().Where(type => type.Name == TheFormerBaseClass).Select(type => type.FullName),
                Is.Empty,
                "Put what the metrics services share on a class of its own that they are handed, instead of on a base class.");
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
