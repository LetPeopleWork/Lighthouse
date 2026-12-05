using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.Architecture.ForecastLogicFixtures;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The forecast of an item is composed in one place, the Forecasting aggregate of that item. The types
    /// that still compose it elsewhere are held where they are today, by name, and the list may only shrink:
    /// it is compared in both directions, so a newcomer fails and an entry that no longer builds it fails
    /// until it is deleted. The comparison is driven here with made-up types in a fixture namespace, because
    /// the two failure directions cannot be shown on the real code without breaking it.
    /// </summary>
    [TestFixture]
    public class ForecastLogicLivesInForecastingArchUnitTest
    {
        private const string ItemForecastType = "Lighthouse.Backend.Modules.Forecasting.Domain.ItemForecast";

        private const string AnyNamespace = ".*";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.ForecastLogicFixtures$";

        private static readonly string AggregatedForecastType = typeof(AggregatedWhenForecast).FullName!;

        /// <summary>
        /// Types other than the item's forecast that build the aggregated forecast today. Delete an entry when
        /// its type stops building it; never add one.
        /// </summary>
        private static readonly string[] TypesThatBuildItOutsideTheItemForecast =
        [
            "Lighthouse.Backend.Models.Feature",
            "Lighthouse.Backend.Models.Forecast.DeliveryCompletionForecast",
        ];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(BuildsTheAggregatedForecastDirectly).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(AggregatedWhenForecast).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { FixtureModule, ProductionModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        // ---- The real code ----

        [Test]
        public void TheAggregatedForecast_IsBuiltOutsideTheItemForecastOnlyByTheTypesOnTheList()
        {
            Assert.That(TypesThatBuildItOutsideTheItemForecast, Has.Length.EqualTo(2).And.Unique);

            AssertOnlyTheItemForecastBuildsIt(ProductionModule.Value, AnyNamespace, TypesThatBuildItOutsideTheItemForecast);
        }

        [Test]
        public void TheItemForecast_BuildsTheAggregatedForecast()
        {
            Assert.That(
                BuildersOfTheAggregatedForecastIn(ProductionModule.Value, AnyNamespace),
                Does.Contain(ItemForecastType),
                "The forecast of an item is composed by its Forecasting aggregate: move the composition from Feature into ItemForecast.");
        }

        // ---- The two-way comparison, driven with made-up types ----

        [Test]
        public void AMadeUpTypeThatBuildsTheAggregatedForecastAndIsNotListed_FailsAndIsNamed()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheItemForecastBuildsIt(FixtureModule.Value, FixtureNamespace, []));

            Assert.That(
                failure!.Message,
                Does.Contain(typeof(BuildsTheAggregatedForecastDirectly).FullName)
                    .And.Contain(typeof(BuildsTheAggregatedForecastInALambda).FullName)
                    .And.Contain(typeof(BuildsTheAggregatedForecastInAnAsyncMethod).FullName));
        }

        [Test]
        public void ATypeThatOnlyPassesTheAggregatedForecastOn_IsNotABuilder()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheItemForecastBuildsIt(FixtureModule.Value, FixtureNamespace, []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(OnlyPassesTheAggregatedForecastOn).FullName).And.Not.Contain(typeof(UnrelatedToForecasts).FullName));
        }

        [Test]
        public void ABuilderInALambdaOrAnAsyncMethod_IsReportedAgainstTheTypeThatWroteIt()
        {
            var builders = BuildersOfTheAggregatedForecastIn(FixtureModule.Value, FixtureNamespace);

            Assert.That(builders, Does.Contain(typeof(BuildsTheAggregatedForecastInALambda).FullName));
            Assert.That(builders, Does.Contain(typeof(BuildsTheAggregatedForecastInAnAsyncMethod).FullName));
            Assert.That(builders, Has.None.Contain("+<"), "a compiler-made nested type must never be reported by its own name");
        }

        [Test]
        public void AListedTypeThatNoLongerBuildsTheAggregatedForecast_FailsAndIsNamedUntilItIsDeleted()
        {
            var allBuilders = BuildersOfTheAggregatedForecastIn(FixtureModule.Value, FixtureNamespace);
            var listed = allBuilders.Append(typeof(UnrelatedToForecasts).FullName!).ToList();

            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheItemForecastBuildsIt(FixtureModule.Value, FixtureNamespace, listed));

            Assert.That(failure!.Message, Does.Contain(typeof(UnrelatedToForecasts).FullName).And.Contain("delete"));
        }

        [Test]
        public void ATypeListedExactlyAsItBuildsTheAggregatedForecast_Passes()
        {
            var allBuilders = BuildersOfTheAggregatedForecastIn(FixtureModule.Value, FixtureNamespace);

            Assert.That(allBuilders, Is.Not.Empty, "the fixtures no longer build the aggregated forecast, so this check proves nothing");
            Assert.DoesNotThrow(() => AssertOnlyTheItemForecastBuildsIt(FixtureModule.Value, FixtureNamespace, allBuilders));
        }

        // ---- The scan the comparison is fed from ----

        private static void AssertOnlyTheItemForecastBuildsIt(ModuleDefinition module, string namespacePattern, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                BuildersOfTheAggregatedForecastIn(module, namespacePattern).Where(builder => builder != ItemForecastType),
                listed,
                "Only ItemForecast composes the forecast of an item: ask it, do not build the aggregated forecast here.");

        // Read from the compiled IL: a type builds the aggregated forecast when one of its methods, lambdas
        // or async methods creates one. A lambda or async method counts for the type that wrote it.
        private static List<string> BuildersOfTheAggregatedForecastIn(ModuleDefinition module, string namespacePattern)
            => module.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, namespacePattern))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(BuildsTheAggregatedForecast))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();

        private static bool BuildsTheAggregatedForecast(MethodDefinition method)
            => method.HasBody
                && method.Body.Instructions.Any(instruction => instruction.OpCode == OpCodes.Newobj
                    && instruction.Operand is MethodReference constructor
                    && constructor.DeclaringType.FullName == AggregatedForecastType);

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}
