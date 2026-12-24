using Lighthouse.Backend.Models.KernelFixtures.Clean;
using Lighthouse.Backend.Models.KernelFixtures.Offending;
using Lighthouse.Backend.Models.KernelFixtures.OffendingInAnAsyncBody;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update.KernelFixtures;
using Lighthouse.Backend.Services.KernelFixtures;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Tests.Architecture.KernelRowFixtures;
using Lighthouse.Backend.Tests.Architecture.KernelRowFixtures.Models;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.KernelRowFixtures
{
    internal interface IUsedByOneContext
    {
    }

    internal interface IUsedByTwoContexts
    {
    }

    internal interface IUsedByAContextAndAnotherContextsModelsType
    {
    }

    internal interface IUsedByAContextAndAPlatformModelsType
    {
    }
}

namespace Lighthouse.Backend.Tests.Architecture.KernelRowFixtures.Models
{
    internal sealed class AModelsTypeOfAlpha : IUsedByOneContext
    {
    }

    internal sealed class AModelsTypeOfBeta : IUsedByAContextAndAnotherContextsModelsType
    {
    }

    internal sealed class AModelsTypeOfThePlatform : IUsedByAContextAndAPlatformModelsType
    {
    }
}

namespace Lighthouse.Backend.Tests.Architecture.KernelRowFixtures.Modules.Alpha
{
    internal sealed class AlphaRecord : IUsedByOneContext, IUsedByTwoContexts, IUsedByAContextAndAnotherContextsModelsType, IUsedByAContextAndAPlatformModelsType
    {
    }
}

namespace Lighthouse.Backend.Tests.Architecture.KernelRowFixtures.Modules.Beta
{
    internal sealed class BetaRecord : IUsedByTwoContexts
    {
    }
}

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The two kernel rules hold on the real code with no list of exceptions, so the real code alone cannot show
    /// that a new offender would fail. Here the same rules run over made-up types: a Model that reaches into
    /// Services or the update queue must fail and be named, and one that does not must pass.
    /// </summary>
    [TestFixture]
    [Category("stories-6367-6369")]
    [Category("slice-s04a")]
    public class KernelRulesCatchANewOffenderArchUnitTest
    {
        private const string OffendingModels = @"^Lighthouse\.Backend\.Models\.KernelFixtures\.Offending(\.|$)";

        private const string CleanModels = @"^Lighthouse\.Backend\.Models\.KernelFixtures\.Clean(\.|$)";

        private const string AsyncOnlyModels = @"^Lighthouse\.Backend\.Models\.KernelFixtures\.OffendingInAnAsyncBody(\.|$)";

        private const string FixtureServices = @"^Lighthouse\.Backend\.Services\.KernelFixtures(\.|$)";

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(OffendingModel).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static List<string> RowsUsedByFewerThanTwoContexts(CataloguedCode code, IEnumerable<string> kernelTypes)
            => [.. kernelTypes
                .Select(type => (Type: type, Contexts: ContextsUsing(code, type)))
                .Where(row => row.Contexts.Count < 2)
                .Select(row => $"{row.Type} is used by [{string.Join(", ", row.Contexts)}]")];

        // Many types a context owns still wait in the Models for their move, so a context uses a kernel row through its
        // module and through the Models types the catalogue names it the owner of. Only the namespaces under the modules
        // are contexts, so an owner that has none there, such as the platform or the kernel itself, does not count.
        private static List<string> ContextsUsing(CataloguedCode code, string kernelType)
        {
            var owners = code.Rows.ToDictionary(row => $"{code.ModelsRoot}.{row.Type}", row => row.Owner, StringComparer.Ordinal);
            var ownersUsingIt = UsersIn(code.Module, code.ModelsRoot, kernelType)
                .Select(user => owners.GetValueOrDefault(user.Split('+')[0]))
                .ToHashSet(StringComparer.Ordinal);

            return [.. ContextsOf(code)
                .Where(context => UsersIn(code.Module, $"{code.ModulesRoot}.{context}", kernelType).Any() || ownersUsingIt.Contains(context))
                .Order(StringComparer.Ordinal)];
        }

        private static IEnumerable<string> ContextsOf(CataloguedCode code)
        {
            var contextRoot = new Regex($@"^{Regex.Escape(code.ModulesRoot)}\.(?<context>[A-Za-z0-9_]+)(\.|$)", RegexOptions.None, TimeSpan.FromSeconds(1));

            return code.Module.Types
                .Select(type => contextRoot.Match(type.Namespace))
                .Where(found => found.Success)
                .Select(found => found.Groups["context"].Value)
                .Distinct(StringComparer.Ordinal);
        }

        private static IEnumerable<string> UsersIn(ModuleDefinition module, string root, string kernelType)
            => IlDependencies.DependentsIn(module, $@"^{Regex.Escape(root)}(\.|$)", type => type.FullName == kernelType).Select(user => user.TypeName);

        private sealed record CataloguedCode(ModuleDefinition Module, string ModulesRoot, string ModelsRoot, IReadOnlyList<CatalogueRow> Rows);

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (FixtureModule.IsValueCreated)
            {
                FixtureModule.Value.Dispose();
            }
        }

        [OneTimeTearDown]
        public void DisposeTheProductionModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void EveryKernelRow_IsUsedByTwoOrMoreContexts()
        {
            var code = new CataloguedCode(ProductionModule.Value, "Lighthouse.Backend.Modules", KernelCatalogue.TheModelsRoot, KernelCatalogue.Rows);

            var tooFew = RowsUsedByFewerThanTwoContexts(code, KernelCatalogue.TheKernelTypes.Select(type => $"{KernelCatalogue.TheModelsRoot}.{type}"));

            Assert.That(tooFew, Is.Empty,
                $"{tooFew.Count} of the {KernelCatalogue.TheKernelTypes.Count} Kernel rows are used by fewer than two contexts: {string.Join("; ", tooFew)}." + Environment.NewLine +
                "Why it matters: a type only one context uses is that context's own type, and the shared kernel is meant for what several contexts build on. " +
                "How to fix: move the type to its single user, and take its Kernel row off the catalogue.");
        }

        [Test]
        public void AKernelRowUsedByOnlyOneContext_IsNamedAndOneUsedByTwoIsNot()
        {
            CatalogueRow[] rows =
            [
                CatalogueRow.Free(nameof(AModelsTypeOfAlpha), "Alpha"),
                CatalogueRow.Free(nameof(AModelsTypeOfBeta), "Beta"),
                CatalogueRow.Free(nameof(AModelsTypeOfThePlatform), "Platform"),
            ];
            var fixtures = typeof(IUsedByOneContext).Namespace;
            var code = new CataloguedCode(FixtureModule.Value, $"{fixtures}.Modules", $"{fixtures}.Models", rows);
            string[] kernelTypes =
            [
                typeof(IUsedByOneContext).FullName!,
                typeof(IUsedByTwoContexts).FullName!,
                typeof(IUsedByAContextAndAnotherContextsModelsType).FullName!,
                typeof(IUsedByAContextAndAPlatformModelsType).FullName!,
            ];

            var tooFew = RowsUsedByFewerThanTwoContexts(code, kernelTypes);

            Assert.That(tooFew, Is.EqualTo(new[]
                {
                    $"{typeof(IUsedByOneContext).FullName} is used by [Alpha]",
                    $"{typeof(IUsedByAContextAndAPlatformModelsType).FullName} is used by [Alpha]",
                }),
                $"Of {kernelTypes.Length} made-up Kernel rows the rule named [{string.Join("; ", tooFew)}], and should name only the two that a single context uses." + Environment.NewLine +
                "Why it matters: a rule that cannot fail lets a context-owned type sit in the kernel. How to fix: count each context once, whether its module or a Models type it owns uses the row, and count no owner that is not a context.");
        }

        [Test]
        public void AModelThatReachesIntoServices_FailsTheKernelRuleAndIsNamed()
        {
            var verdict = KernelRules.ModelsDoNotDependOnServices(FixtureModule.Value, OffendingModels, FixtureServices);

            var failure = Assert.Throws<AssertionException>(verdict.Check);

            Assert.That(failure!.Message, Does.Contain(typeof(OffendingModel).FullName));
        }

        [Test]
        public void AModelThatStaysInsideTheKernel_PassesTheKernelRule()
        {
            var verdict = KernelRules.ModelsDoNotDependOnServices(FixtureModule.Value, CleanModels, FixtureServices);

            Assert.That(verdict.Examined, Does.Contain(typeof(CleanModel).FullName), "the rule must have looked at the clean Model, or passing proves nothing");
            Assert.DoesNotThrow(verdict.Check);
        }

        [Test]
        public void AModelThatReachesIntoTheUpdateQueue_FailsTheUpdateQueueRuleAndIsNamed()
        {
            var verdict = KernelRules.ModelsDoNotDependOnTheUpdateQueue(FixtureModule.Value, OffendingModels);

            var failure = Assert.Throws<AssertionException>(verdict.Check);

            Assert.That(
                failure!.Message,
                Does.Contain(typeof(OffendingModel).FullName).And.Contain(typeof(AFixtureUpdateKind).FullName),
                "a Model naming an enum that lives in the update queue's namespace must fail");
        }

        [Test]
        public void AModelThatReachesIntoServicesOnlyInsideAnAsyncMethod_FailsTheKernelRuleAndIsNamed()
        {
            var verdict = KernelRules.ModelsDoNotDependOnServices(FixtureModule.Value, AsyncOnlyModels, FixtureServices);

            var failure = Assert.Throws<AssertionException>(verdict.Check);

            Assert.That(failure!.Message, Does.Contain(typeof(ServicesOnlyInAnAsyncBodyModel).FullName));
        }

        [Test]
        public void AModelThatReachesIntoTheUpdateQueueOnlyInsideAnAsyncMethod_FailsTheUpdateQueueRuleAndIsNamed()
        {
            var verdict = KernelRules.ModelsDoNotDependOnTheUpdateQueue(FixtureModule.Value, AsyncOnlyModels);

            var failure = Assert.Throws<AssertionException>(verdict.Check);

            Assert.That(failure!.Message, Does.Contain(typeof(UpdateQueueOnlyInAnAsyncBodyModel).FullName));
        }

        [Test]
        public void AModelThatStaysInsideTheKernel_PassesTheUpdateQueueRule()
        {
            var verdict = KernelRules.ModelsDoNotDependOnTheUpdateQueue(FixtureModule.Value, CleanModels);

            Assert.That(verdict.Examined, Does.Contain(typeof(CleanModel).FullName), "the rule must have looked at the clean Model, or passing proves nothing");
            Assert.DoesNotThrow(verdict.Check);
        }
    }
}

namespace Lighthouse.Backend.Services.KernelFixtures
{
    internal sealed class AServiceType
    {
        public int Answer => 42;
    }
}

namespace Lighthouse.Backend.Services.Implementation.BackgroundServices.Update.KernelFixtures
{
    internal enum AFixtureUpdateKind
    {
        Team,
        Features,
    }
}

namespace Lighthouse.Backend.Models.KernelFixtures.Offending
{
    internal sealed class OffendingModel(AServiceType service, AFixtureUpdateKind kind)
    {
        public AServiceType Service { get; } = service;

        public AFixtureUpdateKind Kind { get; } = kind;
    }
}

namespace Lighthouse.Backend.Models.KernelFixtures.OffendingInAnAsyncBody
{
    internal sealed class ServicesOnlyInAnAsyncBodyModel
    {
        public async Task<int> AnswerAsync()
        {
            await Task.Yield();
            return new AServiceType().Answer;
        }
    }

    internal sealed class UpdateQueueOnlyInAnAsyncBodyModel
    {
        public async Task<int> CountAsync()
        {
            await Task.Yield();
            return Enum.GetValues<AFixtureUpdateKind>().Length;
        }
    }
}

namespace Lighthouse.Backend.Models.KernelFixtures.Clean
{
    internal sealed class CleanModel
    {
        public int Answer => 42;
    }
}
