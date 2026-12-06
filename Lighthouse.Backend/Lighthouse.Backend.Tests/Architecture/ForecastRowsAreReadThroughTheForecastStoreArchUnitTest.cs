using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.Architecture.ForecastRowFixtures;
using Microsoft.EntityFrameworkCore;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The stored forecast rows of an item are read through one place. A type reads them when it asks the database
    /// context for their sets or includes the histogram of a row. The types that still do so are held where they are
    /// today, by name, and the list may only shrink: it is compared in both directions, so a newcomer fails and an
    /// entry that no longer reads the rows fails until it is deleted. The comparison is driven here with made-up types in a fixture namespace, because the two failure
    /// directions cannot be shown on the real code without breaking it. The database context itself is not a reader:
    /// it only maps the rows to their tables.
    /// </summary>
    [TestFixture]
    public class ForecastRowsAreReadThroughTheForecastStoreArchUnitTest
    {
        private const string ItemForecastStoreType = "Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore";

        private const string TheMappingOfTheRows = "Lighthouse.Backend.Data.LighthouseAppContext";

        private const string AnyNamespace = ".*";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.ForecastRowFixtures$";

        private const string TheHistogramOfARow = "get_SimulationResults";

        private static readonly string[] RowTypes =
        [
            typeof(ForecastBase).FullName!,
            typeof(WhenForecast).FullName!,
            typeof(StartForecast).FullName!,
            typeof(IndividualSimulationResult).FullName!,
        ];

        /// <summary>
        /// Types that include or ask for the forecast rows today, the store that will own them included. Delete an
        /// entry when its type stops reading the rows; never add one.
        /// </summary>
        private static readonly string[] TypesThatReadTheRows =
        [
            "Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore",
        ];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(IncludesTheCompletionRows).Assembly));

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
        public void TheForecastRows_AreReadOnlyByTheTypesOnTheList()
        {
            Assert.That(TypesThatReadTheRows, Is.Unique);

            var missing = TypesThatReadTheRows.Where(type => ProductionModule.Value.GetType(type) is null).ToList();
            Assert.That(missing, Is.Empty, $"Listed types that do not exist: {string.Join(", ", missing)}. They must be created: add each under its namespace so the rows can be read there.");

            AssertOnlyTheListedTypesReadTheRows(ProductionModule.Value, AnyNamespace, TypesThatReadTheRows);
        }

        [Test]
        public void TheItemForecastStore_ReadsTheRowsItOwns()
        {
            Assert.That(
                TypesThatReadTheRowsIn(ProductionModule.Value, AnyNamespace),
                Does.Contain(ItemForecastStoreType),
                "The forecast rows are owned by Forecasting's store: add ItemForecastStore under Modules/Forecasting/Adapters/Persistence and read the rows there.");
        }

        // ---- The two-way comparison, driven with made-up types ----

        [Test]
        public void AMadeUpTypeThatReadsTheRowsAndIsNotListed_FailsAndIsNamed()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheListedTypesReadTheRows(FixtureModule.Value, FixtureNamespace, []));

            Assert.That(
                failure!.Message,
                Does.Contain(typeof(IncludesTheCompletionRows).FullName)
                    .And.Contain(typeof(IncludesTheStartRowsInALambda).FullName)
                    .And.Contain(typeof(AsksTheContextForTheStartRows).FullName));
        }

        [Test]
        public void ATypeThatOnlyHoldsTheRowsOffAFeatureInMemory_IsNotAReader()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheListedTypesReadTheRows(FixtureModule.Value, FixtureNamespace, []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(CountsTheRowsOffAFeatureInMemory).FullName).And.Not.Contain(typeof(UnrelatedToForecastRows).FullName));
        }

        [Test]
        public void AnIncludeOfTheHistogramOnRowsHandedIn_IsReported()
        {
            Assert.That(
                TypesThatReadTheRowsIn(FixtureModule.Value, FixtureNamespace),
                Does.Contain(typeof(IncludesTheHistogramOfRowsItWasHanded).FullName));
        }

        [Test]
        public void AnIncludeInALambda_IsReportedAgainstTheTypeThatWroteIt()
        {
            var readers = TypesThatReadTheRowsIn(FixtureModule.Value, FixtureNamespace);

            Assert.That(readers, Does.Contain(typeof(IncludesTheStartRowsInALambda).FullName));
            Assert.That(readers, Has.None.Contain("+<"), "a compiler-made nested type must never be reported by its own name");
        }

        [Test]
        public void AListedTypeThatNoLongerReadsTheRows_FailsAndIsNamedUntilItIsDeleted()
        {
            var allReaders = TypesThatReadTheRowsIn(FixtureModule.Value, FixtureNamespace);
            var listed = allReaders.Append(typeof(UnrelatedToForecastRows).FullName!).ToList();

            var failure = Assert.Throws<AssertionException>(
                () => AssertOnlyTheListedTypesReadTheRows(FixtureModule.Value, FixtureNamespace, listed));

            Assert.That(failure!.Message, Does.Contain(typeof(UnrelatedToForecastRows).FullName).And.Contain("delete"));
        }

        [Test]
        public void ATypeListedExactlyAsItReadsTheRows_Passes()
        {
            var allReaders = TypesThatReadTheRowsIn(FixtureModule.Value, FixtureNamespace);

            Assert.That(allReaders, Is.Not.Empty, "the fixtures no longer read the forecast rows, so this check proves nothing");
            Assert.DoesNotThrow(() => AssertOnlyTheListedTypesReadTheRows(FixtureModule.Value, FixtureNamespace, allReaders));
        }

        // ---- The scan the comparison is fed from ----

        private static void AssertOnlyTheListedTypesReadTheRows(ModuleDefinition module, string namespacePattern, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                TypesThatReadTheRowsIn(module, namespacePattern),
                listed,
                "The forecast rows of an item are read through Forecasting's reader and store: ask IItemForecastReader instead of including or setting the rows here.");

        // Read from the compiled IL: a type reads the rows when one of its methods, lambdas or async methods asks the
        // context for a set of them or names the histogram of a row inside an expression (which is what an Include is).
        // A lambda or async method counts for the type that wrote it.
        private static List<string> TypesThatReadTheRowsIn(ModuleDefinition module, string namespacePattern)
            => module.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, namespacePattern))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(ReadsTheRows))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Where(type => type != TheMappingOfTheRows)
                .Order(StringComparer.Ordinal)
                .ToList();

        private static bool ReadsTheRows(MethodDefinition method)
            => method.HasBody
                && method.Body.Instructions.Any(instruction => AsksForASetOfTheRows(instruction) || IncludesTheHistogramOfARow(instruction));

        // An expression tree names a member by its token, and the compiler takes the token from the type that
        // declares the member, whichever row type the lambda was written against.
        private static bool IncludesTheHistogramOfARow(Instruction instruction)
            => instruction.OpCode == OpCodes.Ldtoken
                && instruction.Operand is MethodReference navigation
                && navigation.Name == TheHistogramOfARow
                && RowTypes.Contains(navigation.DeclaringType.FullName);

        private static bool AsksForASetOfTheRows(Instruction instruction)
            => instruction.Operand is GenericInstanceMethod { Name: nameof(DbContext.Set) } asked
                && asked.GenericArguments.Any(argument => RowTypes.Contains(argument.FullName));

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.ForecastRowFixtures
{
    internal sealed class IncludesTheCompletionRows
    {
        public IQueryable<WhenForecast> Read(DbContext context) => context.Set<WhenForecast>().Include(row => row.SimulationResults);
    }

    internal sealed class IncludesTheStartRowsInALambda
    {
        public Func<DbContext, IQueryable<StartForecast>> Read { get; } = context => context.Set<StartForecast>();
    }

    internal sealed class AsksTheContextForTheStartRows
    {
        public DbSet<StartForecast> Rows(DbContext context) => context.Set<StartForecast>();
    }

    internal sealed class IncludesTheHistogramOfRowsItWasHanded
    {
        public IQueryable<WhenForecast> Read(IQueryable<WhenForecast> rows) => rows.Include(row => row.SimulationResults);
    }

    internal sealed class CountsTheRowsOffAFeatureInMemory
    {
        public int Count(IReadOnlyList<WhenForecast> rows) => rows.Count;
    }

    internal sealed class UnrelatedToForecastRows
    {
        public int Answer => 42;
    }
}
