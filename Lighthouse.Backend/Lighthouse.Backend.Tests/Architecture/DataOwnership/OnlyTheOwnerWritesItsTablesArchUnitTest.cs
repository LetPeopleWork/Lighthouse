using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.DataOwnershipFixtures.Beta;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Only the context that owns a table writes it. Read from the compiled code of every production type, lambdas and async methods
    /// counted against the type that wrote them. Today's writers of another context's table are listed by name in three lists, by who
    /// writes: another context, the Platform lane by design, and code that is in no module yet. Each list is compared with the code
    /// both ways: a writer not on its list fails and is named with the table, and a listed writer that no longer writes fails until
    /// it is deleted, so the lists only shrink.
    /// The rule has a ceiling: raw SQL text is not parsed, and a method on another context's entity that changes its own fields
    /// is not seen as a write. Only calls to the sets, the database context, the bulk update and delete, the repositories and the
    /// entity's property setters are. The same rule runs on made-up contexts, one planted writer per way of writing, so a rule
    /// that names nothing cannot pass.
    /// The lists live in WritesIntoAnotherContextsTable as three static lists of "Writer -> Table" lines: CrossContextWriters,
    /// PlatformWritesByDesign and WritersNotYetInAModule.
    /// </summary>
    [TestFixture]
    public class OnlyTheOwnerWritesItsTablesArchUnitTest
    {
        private const string TheFixturesNamespace = "Lighthouse.Backend.Modules.DataOwnershipFixtures";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(Gadget).Assembly));

        [Test]
        public void EveryWriteOfAnotherContextsTableByAnotherContext_IsOnTheCrossContextList_AndEveryListedWriterStillWrites()
        {
            var writes = TheProductionWrites();

            TheListComparison.AssertListMatches(writes, WriterKind.CrossContext, TheListedWriters.For(WriterKind.CrossContext));
        }

        [Test]
        public void EveryWriteOfAnotherContextsTableByThePlatformLane_IsOnThePlatformList_AndEveryListedWriterStillWrites()
        {
            var writes = TheProductionWrites();

            TheListComparison.AssertListMatches(writes, WriterKind.PlatformByDesign, TheListedWriters.For(WriterKind.PlatformByDesign));
        }

        [Test]
        public void EveryWriteOfATableByCodeInNoModule_IsOnTheNotYetInAModuleList_AndEveryListedWriterStillWrites()
        {
            var writes = TheProductionWrites();

            TheListComparison.AssertListMatches(writes, WriterKind.NotYetInAModule, TheListedWriters.For(WriterKind.NotYetInAModule));
        }

        [TestCase("Alpha.AddsGadgetsThroughTheSet", WriterKind.CrossContext)]
        [TestCase("Alpha.ClearsGadgetsWithOneStatement", WriterKind.CrossContext)]
        [TestCase("Alpha.UpdatesGadgetsThroughTheSet", WriterKind.CrossContext)]
        [TestCase("Alpha.AttachesGadgetsThroughTheSet", WriterKind.CrossContext)]
        [TestCase("Alpha.RenamesGadgetsWithOneStatement", WriterKind.CrossContext)]
        [TestCase("Alpha.RenamesAGadget", WriterKind.CrossContext)]
        [TestCase("Alpha.RemovesGadgetsInsideALambda", WriterKind.CrossContext)]
        [TestCase("Alpha.AddsGadgetsThroughTheRepositoryPort", WriterKind.CrossContext)]
        [TestCase("Alpha.AddsGadgetsThroughANamedRepository", WriterKind.CrossContext)]
        [TestCase("GadgetRepository", WriterKind.CrossContext)]
        [TestCase("PlatformLane.SweepsGadgets", WriterKind.PlatformByDesign)]
        [TestCase("RemovesGadgetsFromOutsideEveryModule", WriterKind.NotYetInAModule)]
        public void AWriterOfAnotherContextsTable_IsNamedWithItsTableOnTheListItBelongsOn(string writerInTheMadeUpContexts, WriterKind expectedList)
        {
            var writer = $"{TheFixturesNamespace}.{writerInTheMadeUpContexts}";

            var writes = TheMadeUpWrites().Where(write => write.Writer == writer).ToList();

            Assert.That(
                writes.Select(write => (write.Table, write.Kind)),
                Is.EqualTo(new[] { (writerInTheMadeUpContexts == "GadgetRepository" ? "Cog" : "Gadget", expectedList) }),
                $"WHAT: the rule did not name {writer} with exactly the one table it writes of another context, on the {expectedList} list (it named: {string.Join(", ", writes.Select(write => write.Label))}). WHY: a way of writing the rule cannot see is a way to write another context's table unnoticed. HOW: read this kind of call as a write, and not the table the writer owns.");
        }

        [Test]
        public void ReadingAnotherContextsTable_WritingYourOwn_FillingANewRow_AndACopyConstructor_AreNotNamed()
        {
            var namedWriters = TheMadeUpWrites().Select(write => write.Writer).ToHashSet(StringComparer.Ordinal);
            string[] writersOfTheirOwnTablesOrOnlyReaders =
            [
                $"{TheFixturesNamespace}.Alpha.ReadsGadgets",
                $"{TheFixturesNamespace}.Alpha.CogKeeper",
                $"{TheFixturesNamespace}.Beta.GadgetKeeper",
                $"{TheFixturesNamespace}.Alpha.FillsInANewGadget",
                $"{TheFixturesNamespace}.Alpha.GadgetBase",
            ];

            Assert.That(
                namedWriters.Intersect(writersOfTheirOwnTablesOrOnlyReaders),
                Is.Empty,
                "WHAT: the rule named a writer that only reads another context's table, or that writes the table its own context owns. WHY: a rule that names these fails the build for what the design allows. HOW: count only writes of a table the writer's context does not own.");
        }

        [Test]
        public void AnUnlistedWriterOfAnotherContextsTable_FailsTheListComparisonNamingWriterAndTable()
        {
            var writes = TheMadeUpWrites();

            var failure = Assert.Throws<AssertionException>(() => TheListComparison.AssertListMatches(writes, WriterKind.CrossContext, []));

            Assert.That(
                failure.Message,
                Does.Contain($"{TheFixturesNamespace}.Alpha.AddsGadgetsThroughTheSet -> Gadget"),
                "WHAT: the failure for an unlisted writer does not name the writer type and the table. WHY: the maintainer must see who writes what without reading IL. HOW: name each offender as 'Writer -> Table'.");
        }

        [Test]
        public void AListedWriterThatNoLongerWrites_FailsTheListComparisonNamingIt()
        {
            var writes = TheMadeUpWrites();
            var staleEntry = $"{TheFixturesNamespace}.Alpha.StoppedWritingLongAgo -> Gadget";
            var listedAsToday = writes.Where(write => write.Kind == WriterKind.CrossContext).Select(write => write.Label).Append(staleEntry);

            var failure = Assert.Throws<AssertionException>(() => TheListComparison.AssertListMatches(writes, WriterKind.CrossContext, listedAsToday));

            Assert.That(
                failure.Message,
                Does.Contain(staleEntry),
                "WHAT: a listed writer that no longer writes is not named. WHY: a list that never shrinks hides the progress and the next regression. HOW: fail on a listed entry that the code no longer offends, and name it.");
        }

        private static readonly Lazy<IReadOnlyList<TableWrite>> TheProductionWritesOnce = new(() => OwnerOnlyWriteRule.WritesOfAnotherContextsTables(ProductionModule.Value, TheOwnersOfTheRealTables.ByEntity(), WriterRoots.OfTheProduct));

        private static IReadOnlyList<TableWrite> TheProductionWrites() => TheProductionWritesOnce.Value;

        private static IReadOnlyList<TableWrite> TheMadeUpWrites()
            => OwnerOnlyWriteRule.WritesOfAnotherContextsTables(TestModule.Value, TheMadeUpOwners.ByEntity, WriterRoots.OfTheMadeUpContexts, WriterRoots.OnlyTheMadeUpContexts);
    }
}
