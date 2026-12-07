using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.PortfolioFeaturesFixtures;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A Portfolio does not hand out its Features: code that wants the Features of a Portfolio asks Work Items for
    /// them, and the rules over those Features live in Work Items. Reading, setting, loading or mapping the
    /// Portfolio's Features anywhere else is therefore forbidden. The list of readers is empty and compared in both
    /// directions, so a newcomer fails and is named. Only the Portfolio and the model that maps its Features are
    /// exempt, a closed set written next to the rule; a type in it may stop using the member without this rule
    /// failing. The comparison is driven here with made-up types in a fixture namespace, which stand in for the real
    /// member, because the failure cannot be shown on the real code without breaking it, and because the rule must
    /// keep compiling once the real member is gone.
    /// </summary>
    [TestFixture]
    public class PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest
    {
        private const string AnyNamespace = ".*";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.PortfolioFeaturesFixtures$";

        /// <summary>Code that reads, sets, loads or maps the Features of a Portfolio, written "Type.Member uses Owner.Property". Never add an entry.</summary>
        private static readonly string[] ReadersOfThePortfolioFeatures = [];

        /// <summary>The types that declare the Portfolio's Features or map them in the model. Never add an entry.</summary>
        private static readonly string[] DeclarersOfThePortfolioFeatures =
        [
            typeof(Portfolio).FullName!,
            typeof(LighthouseAppContext).FullName!,
        ];

        private static readonly (string Owner, string Property)[] ForbiddenMembers =
        [
            ("Lighthouse.Backend.Models.Portfolio", "Features"),
        ];

        private static readonly (string Owner, string Property)[] MadeUpForbiddenMembers =
        [
            (typeof(MadeUpPortfolioHoldingFeatures).FullName!, nameof(MadeUpPortfolioHoldingFeatures.Features)),
        ];

        private static readonly OpCode[] OpCodesThatUseAMember = [OpCodes.Call, OpCodes.Callvirt, OpCodes.Ldftn, OpCodes.Ldvirtftn, OpCodes.Ldtoken];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(MadeUpPortfolioHoldingFeatures).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        private static readonly Lazy<List<FeaturesUse>> ProductionUses = new(() => UsesIn(ProductionModule.Value, AnyNamespace, ForbiddenMembers));

        private static readonly Lazy<List<FeaturesUse>> FixtureUses = new(() => UsesIn(FixtureModule.Value, FixtureNamespace, MadeUpForbiddenMembers));

        // ---- The real code ----

        [Test]
        public void NothingOutsideThePortfolioReadsItsFeatures_SoTheListOfReadersIsEmpty()
        {
            Assert.That(
                ProductionModule.Value.Types.Select(type => type.FullName),
                Does.Contain(typeof(Portfolio).FullName).And.Contain(typeof(LighthouseAppContext).FullName),
                "the scan no longer sees the Portfolio and the model, so this check proves nothing");

            AssertTheReadersAreExactly(ProductionUses.Value, DeclarersOfThePortfolioFeatures, ReadersOfThePortfolioFeatures);
        }

        // ---- The two-way comparison, driven with made-up types ----

        [Test]
        public void AMadeUpReaderOrSetterOfThePortfolioFeatures_FailsAndIsNamedWithTheMember()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpReaderOfThePortfolioFeatures).FullName}.{nameof(MadeUpReaderOfThePortfolioFeatures.FeaturesOf)} uses {typeof(MadeUpPortfolioHoldingFeatures).FullName}.{nameof(MadeUpPortfolioHoldingFeatures.Features)}")
                    .And.Contain($"{typeof(MadeUpSetterOfThePortfolioFeatures).FullName}.{nameof(MadeUpSetterOfThePortfolioFeatures.Assign)} uses {typeof(MadeUpPortfolioHoldingFeatures).FullName}.{nameof(MadeUpPortfolioHoldingFeatures.Features)}"));
        }

        [Test]
        public void AMadeUpReaderInsideALambda_IsNamedWithTheTypeThatWroteTheLambda()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpReaderOfThePortfolioFeaturesInALambda).FullName}.")
                    .And.Contain($"uses {typeof(MadeUpPortfolioHoldingFeatures).FullName}.{nameof(MadeUpPortfolioHoldingFeatures.Features)}")
                    .And.Not.Contain($"{typeof(MadeUpReaderOfThePortfolioFeaturesInALambda).FullName}+<"));
        }

        [Test]
        public void AMadeUpAsyncReader_IsNamedWithTheTypeThatWroteTheAsyncMethod()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpAsyncReaderOfThePortfolioFeatures).FullName}.")
                    .And.Contain($"uses {typeof(MadeUpPortfolioHoldingFeatures).FullName}.{nameof(MadeUpPortfolioHoldingFeatures.Features)}")
                    .And.Not.Contain($"{typeof(MadeUpAsyncReaderOfThePortfolioFeatures).FullName}+<"));
        }

        [Test]
        public void AMadeUpQueryThatLoadsThePortfolioFeatures_FailsAndIsNamed()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpQueryLoadingThePortfolioFeatures).FullName}.")
                    .And.Contain($"uses {typeof(MadeUpPortfolioHoldingFeatures).FullName}.{nameof(MadeUpPortfolioHoldingFeatures.Features)}"));
        }

        [Test]
        public void AMadeUpTypeThatOnlyHoldsFeaturesOfItsOwn_IsNotNamed()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(MadeUpReaderOfAnotherMemberOfThePortfolio).FullName)
                    .And.Not.Contain(typeof(MadeUpDeliveryHoldingFeatures).FullName)
                    .And.Not.Contain(typeof(MadeUpReaderOfTheFeaturesOfADelivery).FullName),
                "reading another member of the Portfolio, or Features held by something else, is not a read of the Portfolio's Features");
        }

        [Test]
        public void AMadeUpDeclarerOfThePortfolioFeatures_IsNotNamedWhileItIsExemptAndIsNamedWhenItIsNot()
        {
            var declarer = typeof(MadeUpDeclarerOfThePortfolioFeatures).FullName!;

            var withoutTheExemption = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));
            var withTheExemption = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [declarer], []));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(withoutTheExemption!.Message, Does.Contain(declarer), "outside the exempt set the declarer is a reader and must be named");
                Assert.That(withTheExemption!.Message, Does.Not.Contain(declarer), "a type in the exempt set may use the member it declares");
            }
        }

        [Test]
        public void AListedReaderThatNoLongerReads_FailsAndIsNamedUntilItIsDeleted()
        {
            var stale = $"{typeof(MadeUpReaderOfAnotherMemberOfThePortfolio).FullName}.{nameof(MadeUpReaderOfAnotherMemberOfThePortfolio.NameOf)} uses {typeof(MadeUpPortfolioHoldingFeatures).FullName}.{nameof(MadeUpPortfolioHoldingFeatures.Features)}";
            var listed = ReadersIn(FixtureUses.Value, []).Append(stale).ToList();

            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], listed));

            Assert.That(failure!.Message, Does.Contain(stale).And.Contain("delete"));
        }

        // ---- The scan the comparison is fed from ----

        private static void AssertTheReadersAreExactly(IReadOnlyCollection<FeaturesUse> uses, IReadOnlyCollection<string> exemptDeclarers, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                ReadersIn(uses, exemptDeclarers),
                listed,
                "A Portfolio does not hand out its Features: ask Work Items for the Features of a Portfolio, and keep the rules over them in Work Items.");

        private static List<string> ReadersIn(IReadOnlyCollection<FeaturesUse> uses, IReadOnlyCollection<string> exemptDeclarers)
            => [.. uses
                .Where(use => !exemptDeclarers.Contains(use.Writer))
                .Select(use => $"{use.Writer}.{use.Member} uses {use.Owner}.{use.Property}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        // Read from the compiled IL: a call to, or a handle on, the getter or setter of a forbidden member, in any
        // method body. A lambda or async method counts for the type that wrote it. A query that includes the member
        // or a model that maps it loads the member's handle, and that is a use too.
        private static List<FeaturesUse> UsesIn(ModuleDefinition module, string namespacePattern, IReadOnlyCollection<(string Owner, string Property)> forbiddenMembers)
            => [.. module.Types
                .Where(type => Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions
                    .Where(instruction => OpCodesThatUseAMember.Contains(instruction.OpCode) && instruction.Operand is MethodReference)
                    .Select(instruction => (MethodReference)instruction.Operand)
                    .SelectMany(called => forbiddenMembers
                        .Where(forbidden => called.DeclaringType.FullName == forbidden.Owner
                            && (called.Name == $"get_{forbidden.Property}" || called.Name == $"set_{forbidden.Property}"))
                        .Select(forbidden => UseBy(type, method, forbidden)))))
                .Distinct()];

        private static FeaturesUse UseBy(TypeDefinition type, MethodDefinition method, (string Owner, string Property) forbidden)
        {
            var typeName = type.FullName.Replace('/', '+');
            var writer = IlDependencies.DeclaringTypeOf(typeName);
            var compilerMadeLevel = typeName[writer.Length..].TrimStart('+');

            return new FeaturesUse(writer, compilerMadeLevel.Length == 0 ? method.Name : $"{compilerMadeLevel}.{method.Name}", forbidden.Owner, forbidden.Property);
        }

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private sealed record FeaturesUse(string Writer, string Member, string Owner, string Property);
    }
}

namespace Lighthouse.Backend.Tests.Architecture.PortfolioFeaturesFixtures
{
    internal sealed class MadeUpFeature
    {
        public string Name { get; set; } = string.Empty;
    }

    internal sealed class MadeUpPortfolioHoldingFeatures
    {
        public string Name { get; set; } = string.Empty;

        public List<MadeUpFeature> Features { get; } = [];
    }

    internal sealed class MadeUpDeliveryHoldingFeatures
    {
        public List<MadeUpFeature> Features { get; } = [];
    }

    internal sealed class MadeUpReaderOfThePortfolioFeatures
    {
        public List<MadeUpFeature> FeaturesOf(MadeUpPortfolioHoldingFeatures portfolio) => portfolio.Features;
    }

    internal sealed class MadeUpSetterOfThePortfolioFeatures
    {
        public void Assign(MadeUpPortfolioHoldingFeatures portfolio, IEnumerable<MadeUpFeature> features)
        {
            portfolio.Features.Clear();
            portfolio.Features.AddRange(features);
        }
    }

    internal sealed class MadeUpReaderOfThePortfolioFeaturesInALambda
    {
        public Func<IEnumerable<MadeUpPortfolioHoldingFeatures>, int> CountFeatures { get; } = portfolios => portfolios.SelectMany(portfolio => portfolio.Features).Count();
    }

    internal sealed class MadeUpAsyncReaderOfThePortfolioFeatures
    {
        public async Task<int> CountFeaturesAsync(MadeUpPortfolioHoldingFeatures portfolio)
        {
            await Task.Yield();
            return portfolio.Features.Count;
        }
    }

    internal sealed class MadeUpQueryLoadingThePortfolioFeatures
    {
        public Expression<Func<MadeUpPortfolioHoldingFeatures, List<MadeUpFeature>>> TheLoadedMember { get; } = portfolio => portfolio.Features;
    }

    internal sealed class MadeUpReaderOfAnotherMemberOfThePortfolio
    {
        public string NameOf(MadeUpPortfolioHoldingFeatures portfolio) => portfolio.Name;
    }

    internal sealed class MadeUpReaderOfTheFeaturesOfADelivery
    {
        public int CountOf(MadeUpDeliveryHoldingFeatures delivery) => delivery.Features.Count;
    }

    internal sealed class MadeUpDeclarerOfThePortfolioFeatures
    {
        public List<MadeUpFeature> FeaturesOf(MadeUpPortfolioHoldingFeatures portfolio) => portfolio.Features;
    }
}
