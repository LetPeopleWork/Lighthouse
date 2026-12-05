using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.Architecture.ForecastReaderFixtures;
using Lighthouse.Backend.Tests.Architecture.ForecastReaderFixtures.Api;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A reader asks the forecast of an item from Forecasting's reader port instead of asking the Feature. A type
    /// uses the Feature's forecast members when one of its methods, lambdas or async methods calls or names one of
    /// them. The API never does: its controllers and DTOs take the forecast from the port. The readers outside the
    /// API that still do so are held where they are today, by name, and the list may only shrink: it is compared in
    /// both directions, so a newcomer fails and an entry that no longer uses the members fails until it is deleted.
    /// The Feature itself and the database context's table mapping are not readers. The comparison is driven here
    /// with made-up types in a fixture namespace, because the failure directions cannot be shown on the real code
    /// without breaking it.
    /// </summary>
    [TestFixture]
    public class ReadersAskForTheForecastOfAnItemArchUnitTest
    {
        private const string AnyNamespace = ".*";

        private const string TheApi = @"^Lighthouse\.Backend\.API(\..*)?$";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.ForecastReaderFixtures(\.Api)?$";

        private const string FixtureApiNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.ForecastReaderFixtures\.Api$";

        private const string TheFeatureItself = "Lighthouse.Backend.Models.Feature";

        private const string TheMappingOfTheRows = "Lighthouse.Backend.Data.LighthouseAppContext";

        private static readonly string[] ForecastMembers =
        [
            "get_Forecast",
            "get_Forecasts",
            "set_Forecasts",
            "get_StartForecasts",
            "set_StartForecasts",
            "get_WhenWorkBegins",
            "get_TeamsWithoutForecast",
            "CompletionForecastFor",
            "StartForecastFor",
            "GetLikelhoodForDate",
            "SetFeatureForecasts",
            "SetStartForecasts",
        ];

        /// <summary>
        /// Types outside the API that use the Feature's forecast members today. Delete an entry when its type stops
        /// using them; never add one.
        /// </summary>
        private static readonly string[] TypesThatUseTheMembers =
        [
            "Lighthouse.Backend.Models.Delivery",
            "Lighthouse.Backend.Models.Forecast.DeliveryCompletionForecast",
            "Lighthouse.Backend.Modules.Forecasting.Application.ForecastService",
            "Lighthouse.Backend.Modules.Forecasting.Application.WriteBack.WriteBackTriggerService",
            "Lighthouse.Backend.Services.Implementation.Repositories.DeliveryRepository",
            "Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository",
            "Lighthouse.Backend.Services.Implementation.Repositories.PortfolioRepository",
        ];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(AsksTheFeatureForItsLikelihood).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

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
        public void TheApi_DoesNotReadTheForecastOfAnItemFromTheFeatureDirectly()
        {
            var offenders = TypesThatUseTheMembersIn(ProductionModule.Value, TheApi);

            Assert.That(
                offenders,
                Is.Empty,
                $"API types that still read an item's forecast from the Feature directly: {string.Join(", ", offenders)}. The API reads an item's forecast through the forecast port (IItemForecastReader), not from the Feature.");
        }

        [Test]
        public void TheForecastMembers_AreUsedOnlyByTheTypesOnTheList()
        {
            Assert.That(TypesThatUseTheMembers, Is.Unique);

            var missing = TypesThatUseTheMembers.Where(type => ProductionModule.Value.GetType(type) is null).ToList();
            Assert.That(missing, Is.Empty, $"Listed types that do not exist: {string.Join(", ", missing)}. Delete each from the list.");

            AssertOnlyTheListedTypesUseTheMembers(ProductionModule.Value, AnyNamespace, TypesThatUseTheMembers);
        }

        // ---- The two-way comparison, driven with made-up types ----

        [Test]
        public void AMadeUpTypeThatUsesTheMembersAndIsNotListed_FailsAndIsNamed()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheListedTypesUseTheMembers(FixtureModule.Value, FixtureNamespace, []));

            Assert.That(
                failure!.Message,
                Does.Contain(typeof(AsksTheFeatureForItsLikelihood).FullName)
                    .And.Contain(typeof(NamesTheForecastRowsInALambda).FullName)
                    .And.Contain(typeof(ReadsTheStartOfWorkInAnAsyncMethod).FullName)
                    .And.Contain(typeof(AnApiTypeThatStillAsksTheFeature).FullName));
        }

        [Test]
        public void ATypeThatOnlyAsksTheFeatureWhetherItCanBeForecast_IsNotAReader()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheListedTypesUseTheMembers(FixtureModule.Value, FixtureNamespace, []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(OnlyAsksWhetherTheFeatureCanBeForecast).FullName).And.Not.Contain(typeof(UnrelatedToTheFeatureForecast).FullName));
        }

        [Test]
        public void ALambdaOrAsyncMethod_IsReportedAgainstTheTypeThatWroteIt()
        {
            var users = TypesThatUseTheMembersIn(FixtureModule.Value, FixtureNamespace);

            Assert.That(users, Does.Contain(typeof(NamesTheForecastRowsInALambda).FullName).And.Contain(typeof(ReadsTheStartOfWorkInAnAsyncMethod).FullName));
            Assert.That(users, Has.None.Contain("+<"), "a compiler-made nested type must never be reported by its own name");
        }

        [Test]
        public void AMadeUpApiTypeThatAsksTheFeature_IsTheOnlyTypeTheApiRuleNames()
        {
            var offenders = TypesThatUseTheMembersIn(FixtureModule.Value, FixtureApiNamespace);

            Assert.That(offenders, Is.EqualTo(new[] { typeof(AnApiTypeThatStillAsksTheFeature).FullName }));
        }

        public static IEnumerable<string> ListedPositions => TypesThatUseTheMembers;

        [TestCaseSource(nameof(ListedPositions))]
        public void ATypeThatUsesTheMembersAndIsMissingFromItsListPosition_FailsAndIsNamed(string position)
        {
            var failure = Assert.Throws<AssertionException>(
                () => InlineBaseline.AssertMatches(TypesThatUseTheMembers, TypesThatUseTheMembers.Where(type => type != position), "ask the port"));

            Assert.That(failure!.Message, Does.Contain($"Not on the list, and offending: {position}.").And.Not.Contain("no longer offending"));
        }

        [TestCaseSource(nameof(ListedPositions))]
        public void AListedPositionWhoseTypeStoppedUsingTheMembers_FailsAndIsNamedUntilItIsDeleted(string position)
        {
            var failure = Assert.Throws<AssertionException>(
                () => InlineBaseline.AssertMatches(TypesThatUseTheMembers.Where(type => type != position), TypesThatUseTheMembers, "ask the port"));

            Assert.That(failure!.Message, Does.Contain($"On the list, but no longer offending: {position}.").And.Contain("delete").And.Not.Contain("Not on the list"));
        }

        [Test]
        public void AListedTypeThatNoLongerUsesTheMembers_FailsAndIsNamedUntilItIsDeleted()
        {
            var allUsers = TypesThatUseTheMembersIn(FixtureModule.Value, FixtureNamespace);
            var listed = allUsers.Append(typeof(UnrelatedToTheFeatureForecast).FullName!).ToList();

            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheListedTypesUseTheMembers(FixtureModule.Value, FixtureNamespace, listed));

            Assert.That(failure!.Message, Does.Contain(typeof(UnrelatedToTheFeatureForecast).FullName).And.Contain("delete"));
        }

        [Test]
        public void ATypeListedExactlyAsItUsesTheMembers_Passes()
        {
            var allUsers = TypesThatUseTheMembersIn(FixtureModule.Value, FixtureNamespace);

            Assert.That(allUsers, Is.Not.Empty, "the fixtures no longer use the forecast members, so this check proves nothing");
            Assert.DoesNotThrow(() => AssertOnlyTheListedTypesUseTheMembers(FixtureModule.Value, FixtureNamespace, allUsers));
        }

        // ---- The scan the comparison is fed from ----

        private static void AssertOnlyTheListedTypesUseTheMembers(ModuleDefinition module, string namespacePattern, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                TypesThatUseTheMembersIn(module, namespacePattern),
                listed,
                "A reader asks the forecast of an item from Forecasting's reader port: ask IItemForecastReader instead of asking the Feature here.");

        // Read from the compiled IL: a type uses the members when one of its methods, lambdas or async methods calls
        // or names one of them on the Feature. A lambda or async method counts for the type that wrote it.
        private static List<string> TypesThatUseTheMembersIn(ModuleDefinition module, string namespacePattern)
            => module.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, namespacePattern))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(UsesTheMembers))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Where(type => type != TheFeatureItself && type != TheMappingOfTheRows)
                .Order(StringComparer.Ordinal)
                .ToList();

        private static bool UsesTheMembers(MethodDefinition method)
            => method.HasBody && method.Body.Instructions.Any(NamesAForecastMember);

        private static bool NamesAForecastMember(Instruction instruction)
            => instruction.Operand is MethodReference member
                && member.DeclaringType.FullName == typeof(Feature).FullName
                && ForecastMembers.Contains(member.Name);

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.ForecastReaderFixtures
{
    internal sealed class AsksTheFeatureForItsLikelihood
    {
        public double? Read(Feature feature) => feature.GetLikelhoodForDate(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow), []);
    }

    internal sealed class NamesTheForecastRowsInALambda
    {
        public Func<IEnumerable<Feature>, IEnumerable<WhenForecast>> Read { get; } = features => features.SelectMany(feature => feature.Forecasts);
    }

    internal sealed class ReadsTheStartOfWorkInAnAsyncMethod
    {
        public async Task<FeatureStart> Read(Feature feature)
        {
            await Task.Yield();
            return feature.WhenWorkBegins;
        }
    }

    internal sealed class OnlyAsksWhetherTheFeatureCanBeForecast
    {
        public bool Read(Feature feature) => feature.CanBeForecast;
    }

    internal sealed class UnrelatedToTheFeatureForecast
    {
        public int Answer => 42;
    }
}

namespace Lighthouse.Backend.Tests.Architecture.ForecastReaderFixtures.Api
{
    internal sealed class AnApiTypeThatStillAsksTheFeature
    {
        public WhenForecast Read(Feature feature) => feature.Forecast;
    }
}
