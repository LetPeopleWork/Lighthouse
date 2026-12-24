using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.RatchetFixtures;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A leak of the persistence layer is held where it is today, by name, and may only shrink:
    /// driving-adapter types that depend on a repository. A list that held only a count would let one
    /// offender leave and another arrive unseen, so the list names its entries and is compared in both
    /// directions: a newcomer fails, and an entry that no longer offends fails until it is deleted.
    /// The database context itself has no list: no driving adapter may hold it.
    ///
    /// The comparison is a small pure step, driven here with made-up lists, because the two failure
    /// directions cannot be shown on the real code without breaking it. Asking a repository for a
    /// condition needs no list: the condition members are protected, so such a call does not compile.
    /// </summary>
    [TestFixture]
    public class RepositoryLeakRatchetArchUnitTest
    {
        private const string ApiNamespace = @"^Lighthouse\.Backend\.API(\.|$)";

        private const string ThisNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture$";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.RatchetFixtures$";

        /// <summary>
        /// Driving-adapter types that depend on a repository today. Delete an entry when its type stops
        /// depending; never add one.
        /// </summary>
        private static readonly string[] ApiTypesThatDependOnARepository =
        [
            "Lighthouse.Backend.API.DeliveriesController",
            "Lighthouse.Backend.API.DeliveryNotesController",
            "Lighthouse.Backend.API.FeaturesController",
            "Lighthouse.Backend.API.UpperUnitEndpoints",
            "Lighthouse.Backend.API.UpperUnitCollectionEndpoints",
            "Lighthouse.Backend.API.LeafUnitEndpoints",
            "Lighthouse.Backend.API.LeafUnitCollectionEndpoints",
        ];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(ConstructorDependent).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<List<string>> FixtureDependents = new(() => RepositoryDependentsIn(FixtureModule.Value, FixtureNamespace));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { FixtureModule, ProductionModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        // ---- The real code: the lists equal what was verified when they were written ----

        [Test]
        public void TheApi_DependsOnARepositoryOnlyInTheTypesOnTheList()
        {
            Assert.That(ApiTypesThatDependOnARepository, Has.Length.EqualTo(7).And.Unique);

            InlineBaseline.AssertMatches(
                RepositoryDependentsIn(ProductionModule.Value, ApiNamespace),
                ApiTypesThatDependOnARepository,
                "The driving adapter asks a service, not a repository: move the data access behind a service.");
        }

        [Test]
        public void NoApiType_HoldsTheDatabaseContext()
        {
            InlineBaseline.AssertMatches(
                HoldersOfTheDatabaseContextIn(ProductionModule.Value, ApiNamespace),
                [],
                "The driving adapter asks the context that owns the table: move the reads and writes into its module.");
        }

        // ---- The two-way comparison, driven with made-up lists ----

        [Test]
        public void AListThatMatchesTheCodeExactly_Passes()
        {
            Assert.DoesNotThrow(() => InlineBaseline.AssertMatches(["a.cs", "b.cs"], ["a.cs", "b.cs"], "hint"));
        }

        [Test]
        public void ANewOffenderNotOnTheList_FailsAndNamesIt()
        {
            var failure = Assert.Throws<AssertionException>(
                () => InlineBaseline.AssertMatches(["a.cs", "Services/NewOne.cs"], ["a.cs"], "Use the repository."));

            Assert.That(
                failure!.Message,
                Does.Contain("Services/NewOne.cs").And.Contain("Use the repository.").And.Not.Contain("a.cs"),
                "an entry that matches must not be reported");
        }

        [Test]
        public void AListedEntryThatNoLongerOffends_FailsAndNamesItUntilItIsDeleted()
        {
            var failure = Assert.Throws<AssertionException>(
                () => InlineBaseline.AssertMatches(["a.cs"], ["a.cs", "Services/Cleaned.cs"], "hint"));

            Assert.That(failure!.Message, Does.Contain("Services/Cleaned.cs").And.Contain("delete"));
        }

        [Test]
        public void ANewOffenderAndAStaleEntryAtOnce_AreBothNamedInOneFailure()
        {
            var failure = Assert.Throws<AssertionException>(
                () => InlineBaseline.AssertMatches(["Services/Newcomer.cs"], ["Services/Gone.cs"], "hint"));

            Assert.That(failure!.Message, Does.Contain("Services/Newcomer.cs").And.Contain("Services/Gone.cs"));
        }

        [Test]
        public void TheOrderOfTheListsAndRepeatedEntries_DoNotMatter()
        {
            Assert.DoesNotThrow(() => InlineBaseline.AssertMatches(["b.cs", "a.cs", "a.cs"], ["a.cs", "b.cs"], "hint"));
        }

        [Test]
        public void NothingOffendingAgainstAnEmptyList_Passes()
        {
            Assert.DoesNotThrow(() => InlineBaseline.AssertMatches([], [], "hint"));
        }

        // ---- The repository dependency rule, read from the compiled types ----

        [Test]
        public void AConstructorParameterOnARepository_IsADependency()
        {
            Assert.That(FixtureDependents.Value, Does.Contain(typeof(ConstructorDependent).FullName));
        }

        [Test]
        public void ARepositoryNamedOnlyAsAGenericArgument_IsADependency()
        {
            Assert.That(FixtureDependents.Value, Does.Contain(typeof(GenericArgumentDependent).FullName));
        }

        [Test]
        public void AConcreteRepositoryClass_IsADependency()
        {
            Assert.That(FixtureDependents.Value, Does.Contain(typeof(ConcreteRepositoryDependent).FullName));
        }

        [Test]
        public void ALambdaThatAsksForARepository_IsReportedAgainstTheTypeThatWroteIt()
        {
            var dependents = FixtureDependents.Value;

            Assert.That(dependents, Does.Contain(typeof(LambdaDependent).FullName));
            Assert.That(dependents, Has.None.Contain("+<"), "a compiler-made nested type must never be reported by its own name");
        }

        [Test]
        public void AnAsyncMethodThatAsksForARepository_IsReportedAgainstTheTypeThatWroteIt()
        {
            var dependents = FixtureDependents.Value;

            Assert.That(dependents, Does.Contain(typeof(AsyncDependent).FullName));
            Assert.That(dependents, Has.None.Contain("+<"), "a compiler-made nested type must never be reported by its own name");
        }

        [Test]
        public void ATypeThatReadsThroughAServiceContractInTheRepositoriesNamespace_IsNotADependency()
        {
            var dependents = FixtureDependents.Value;

            Assert.That(dependents, Does.Not.Contain(typeof(ReadContractDependent).FullName));
            Assert.That(dependents, Does.Not.Contain(typeof(UnrelatedType).FullName));
        }

        // The nested type used here is a real one the compiler made, so the test fails if the
        // normalisation does nothing: the input differs from the expected answer.
        [Test]
        public void ACompilerMadeNestedType_NormalisesToItsDeclaringType()
        {
            const BindingFlags EveryNestedType = BindingFlags.NonPublic | BindingFlags.Public;

            var nested = typeof(LambdaDependent).GetNestedTypes(EveryNestedType)
                .Concat(typeof(AsyncDependent).GetNestedTypes(EveryNestedType))
                .Where(type => type.Name.StartsWith('<'))
                .ToList();

            Assert.That(nested, Is.Not.Empty, "the fixtures no longer produce a compiler-made nested type, so this check proves nothing");

            foreach (var type in nested)
            {
                Assert.That(IlDependencies.DeclaringTypeOf(type.FullName!), Is.EqualTo(type.DeclaringType!.FullName), type.FullName);
            }
        }

        // A type the code's author nested on purpose is a type in its own right; only the names the compiler
        // makes stand for the method that caused them.
        [Test]
        public void ANestedTypeSomeoneWrote_KeepsItsOwnName()
        {
            Assert.That(IlDependencies.DeclaringTypeOf(typeof(OuterWithAnInnerType.Inner).FullName!), Is.EqualTo(typeof(OuterWithAnInnerType.Inner).FullName));
        }

        [Test]
        public void AnOrdinaryTypeName_IsLeftAlone()
        {
            Assert.That(IlDependencies.DeclaringTypeOf(typeof(ConstructorDependent).FullName!), Is.EqualTo(typeof(ConstructorDependent).FullName));
        }

        // ---- The database context rule, read from the compiled types ----

        [Test]
        public void ATypeThatHoldsTheDatabaseContext_IsNamed_AndOneThatOnlyReadsThroughARepositoryIsNot()
        {
            var holders = HoldersOfTheDatabaseContextIn(FixtureModule.Value, ThisNamespace);
            var repositoryUsers = HoldersOfTheDatabaseContextIn(FixtureModule.Value, FixtureNamespace);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(holders, Does.Contain(typeof(HoldsTheDatabaseContext).FullName));
                Assert.That(repositoryUsers, Is.Empty);
            }
        }

        // ---- The two scans the comparison is fed from ----

        // Read from the compiled IL rather than from ArchUnitNET's dependency graph: in a Release build,
        // which is what CI tests, ArchUnitNET loses a repository used only inside an async method.
        private static List<string> RepositoryDependentsIn(ModuleDefinition module, string namespacePattern)
            => IlDependencies.DependentsIn(module, namespacePattern, RepositoryRecognition.IsRepository)
                .Select(dependent => dependent.TypeName)
                .ToList();

        private static List<string> HoldersOfTheDatabaseContextIn(ModuleDefinition module, string namespacePattern)
            => IlDependencies.DependentsIn(module, namespacePattern, type => type.FullName == typeof(LighthouseAppContext).FullName)
                .Select(dependent => dependent.TypeName)
                .ToList();

        private sealed class HoldsTheDatabaseContext(LighthouseAppContext context)
        {
            public LighthouseAppContext Context { get; } = context;
        }
    }
}
