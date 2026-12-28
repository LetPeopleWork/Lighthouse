using System.Text.RegularExpressions;
using ArchUnitNET.NUnit;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.Architecture.ItemOutlookCallerFixtures;
using Mono.Cecil;
using Mono.Cecil.Cil;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Only the item outlook decides an item's date and the reasons it has none. The item DTOs, the list rows and the
    /// Promises domain build no outlook case, name no reason and do not ask the item forecast which Teams lack a forecast;
    /// they ask the item outlook. The Promises domain reaches Forecasting only through the published outlook types, never
    /// through the item reader, the forecast service or the how-many simulation. The first rule is read from the compiled code and driven with
    /// made-up types too, because its failure cannot be shown on the real code without breaking it.
    /// </summary>
    [TestFixture]
    public class OnlyItemOutlookDecidesAnItemsDateArchUnitTest
    {
        private const string TheCallers = @"^Lighthouse\.Backend\.(API\.(FeatureListRows|DTO\.(FeatureDto|FeatureListRowDto|DeliveryWithLikelihoodDto|FeatureLikelihoodDto))|Modules\.Promises\.Domain\..*)$";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.ItemOutlookCallerFixtures$";

        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        private static readonly OpCode[] OpCodesThatUseAMember = [OpCodes.Call, OpCodes.Callvirt, OpCodes.Newobj, OpCodes.Ldftn, OpCodes.Ldvirtftn, OpCodes.Ldtoken];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(ItemForecast).Assembly));

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(MadeUpCallerBuildingAnOutlook).Assembly));

        [Test]
        public void TheItemDtosTheListRowsAndThePromisesDomain_AskTheItemOutlookInsteadOfDecidingAnOutlookThemselves()
        {
            Assert.That(
                ProductionModule.Value.Types.Select(type => type.FullName),
                Does.Contain(typeof(ItemOutlook).FullName),
                "the scan no longer sees the item outlook, so this check proves nothing");

            AssertNoCallerDecides(DecisionsIn(ProductionModule.Value, TheCallers));
        }

        [Test]
        public void AMadeUpCallerThatBuildsAnOutlookNamesAReasonOrAsksWhichTeamsLackAForecast_FailsAndIsNamed()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertNoCallerDecides(DecisionsIn(FixtureModule.Value, FixtureNamespace)));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpCallerBuildingAnOutlook).FullName}.{nameof(MadeUpCallerBuildingAnOutlook.Build)}")
                    .And.Contain($"{typeof(MadeUpCallerNamingAReason).FullName}.{nameof(MadeUpCallerNamingAReason.Name)}")
                    .And.Contain($"{typeof(MadeUpCallerAskingTheForecast).FullName}.{nameof(MadeUpCallerAskingTheForecast.Ask)}")
                    .And.Not.Contain(nameof(MadeUpCallerAskingTheItemOutlook)));
        }

        [Test]
        public void ThePromisesDomain_ReachesForecastingOnlyThroughThePublishedOutlookNeverTheItemReaderOrTheForecastService()
        {
            Types().That().ResideInNamespaceMatching(@"^Lighthouse\.Backend\.Modules\.Promises\.Domain(\.|$)")
                .Should().NotDependOnAny(Types().That().Are(typeof(IItemForecastReader), typeof(IForecastService), typeof(IHowManySimulation)))
                .Because("the Promises domain is handed outlooks and answers; reading stored forecasts or running one would make its date depend on more than the outlook.")
                .Check(Architecture);
        }

        private static void AssertNoCallerDecides(IEnumerable<string> decisions)
            => InlineBaseline.AssertMatches(
                decisions,
                [],
                "Ask ItemOutlook for the date and the reasons instead of building an outlook case, naming a reason or asking the item forecast which Teams lack a forecast.");

        private static List<string> DecisionsIn(ModuleDefinition module, string namespacePattern)
            => [.. module.Types
                .Where(type => Regex.IsMatch(type.Namespace.Length == 0 ? type.Name : type.Namespace + "." + RootName(type), namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1))
                    || Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions
                    .Where(instruction => OpCodesThatUseAMember.Contains(instruction.OpCode) && instruction.Operand is MethodReference)
                    .Select(instruction => (MethodReference)instruction.Operand)
                    .Where(IsADecision)
                    .Select(called => $"{Writer(type)}.{method.Name} uses {called.DeclaringType.Name}.{called.Name}")))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static bool IsADecision(MethodReference called)
        {
            var owner = called.DeclaringType.FullName;

            return (owner == typeof(ItemForecast).FullName && called.Name == nameof(ItemForecast.LeafUnitsWithoutForecast))
                || (owner.StartsWith(typeof(CompletionOutlook).FullName!, StringComparison.Ordinal)
                    && called.Name is nameof(CompletionOutlook.Forecast) or nameof(CompletionOutlook.NoForecast) or "get_NothingLeft" or ".ctor")
                || (owner.StartsWith(typeof(NoForecastReason).FullName!, StringComparison.Ordinal) && called.Name == ".ctor")
                || (owner == typeof(ForecastRow).FullName && called.Name == ".ctor");
        }

        private static string RootName(TypeDefinition type) => type.Name;

        private static string Writer(TypeDefinition type) => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'));

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.ItemOutlookCallerFixtures
{
    internal sealed class MadeUpCallerBuildingAnOutlook
    {
        public CompletionOutlook Build() => CompletionOutlook.NothingLeft;
    }

    internal sealed class MadeUpCallerNamingAReason
    {
        public NoForecastReason Name() => new NoForecastReason.ItemHasNoChildren(1);
    }

    internal sealed class MadeUpCallerAskingTheForecast
    {
        public IReadOnlyList<int> Ask(ItemForecast forecast) => forecast.LeafUnitsWithoutForecast([]);
    }

    internal sealed class MadeUpCallerAskingTheItemOutlook
    {
        public CompletionOutlook Ask(Lighthouse.Backend.Models.Feature feature, ItemForecast forecast) => ItemOutlook.Of(feature, forecast);
    }
}
