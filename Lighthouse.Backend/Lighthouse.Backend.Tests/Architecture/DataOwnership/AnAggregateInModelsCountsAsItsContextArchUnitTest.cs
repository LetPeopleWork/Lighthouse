using Lighthouse.Backend.Models.DataOwnershipFixtures;
using Lighthouse.Backend.Modules.DataOwnershipFixtures.Alpha;
using Lighthouse.Backend.Modules.DataOwnershipFixtures.PlatformLane;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// The owner-only write rule judges a writer by the context it belongs to, also where its own namespace does not say which one
    /// that is. An aggregate that still sits in the Models belongs to the context the kernel catalogue gives it, and a type nested
    /// in another belongs where its outermost type lives, because the compiled code gives a nested type no namespace. A Models type
    /// that no context owns stays on the list of writers that are in no module yet, so no writer drops out of sight.
    /// The rule runs here on made-up writers and a made-up catalogue; OnlyTheOwnerWritesItsTablesArchUnitTest runs it on the product.
    /// </summary>
    [TestFixture]
    public class AnAggregateInModelsCountsAsItsContextArchUnitTest
    {
        [TestCase(typeof(OwnedAggregateRenamingAnotherContextsGadget), WriterKind.CrossContext)]
        [TestCase(typeof(OwnedAggregateWithAPart.PartRenamingAnotherContextsGadget), WriterKind.CrossContext)]
        [TestCase(typeof(PlatformTypeRenamingAContextsGadget), WriterKind.PlatformByDesign)]
        [TestCase(typeof(KernelTypeRenamingAGadget), WriterKind.NotYetInAModule)]
        [TestCase(typeof(StoreRoom.Shelf.LabelRenamingAnotherContextsGadget), WriterKind.CrossContext)]
        [TestCase(typeof(CleaningRound.StepRenamingAContextsGadget), WriterKind.PlatformByDesign)]
        public void AWriterOfATableItsContextDoesNotOwn_IsNamedWithThatTable_OnTheListOfWhoeverOwnsTheWriter(Type writer, WriterKind expectedList)
        {
            var writes = WritesNamedFor(writer);

            Assert.That(
                writes.Select(write => (write.Table, write.Kind)),
                Is.EqualTo(new[] { ("Gadget", expectedList) }),
                $"WHAT: {writer.FullName} renames a Gadget it does not own and belongs on the {expectedList} list, but the rule said: {Described(writes)}. WHY: a writer on the wrong list, or on none, hides which context writes into another one's table. HOW: take the context of a Models type from the catalogue and the namespace of a nested type from its outermost type, and keep a Models type nobody owns on the list of writers in no module.");
        }

        [TestCase(typeof(OwnedAggregateRenumberingItsOwnContextsCog))]
        [TestCase(typeof(StoreRoom.LabelRenumberingItsOwnContextsCog))]
        public void AWriterOfATableItsOwnContextOwns_IsNotNamed(Type writer)
        {
            var writes = WritesNamedFor(writer);

            Assert.That(
                writes,
                Is.Empty,
                $"WHAT: {writer.FullName} writes a Cog, which its own context owns, but the rule said: {Described(writes)}. WHY: the owner may write its own table, and naming it buries the writers that must change. HOW: take the context of a Models type from the catalogue and the namespace of a nested type from its outermost type, and compare that context with the owner of the table.");
        }

        private static List<TableWrite> WritesNamedFor(Type writer)
            => [.. TheMadeUpWrites.Value.Where(write => write.Writer == writer.FullName)];

        private static string Described(List<TableWrite> writes)
            => writes.Count == 0 ? "nothing" : string.Join(", ", writes.Select(write => $"{write.Label} ({write.Kind})"));

        private static readonly Lazy<IReadOnlyList<TableWrite>> TheMadeUpWrites = new(() => OwnerOnlyWriteRule.WritesOfAnotherContextsTables(
            IlDependencies.ReadModule(typeof(StoreRoom).Assembly),
            TheMadeUpOwners.ByEntity,
            WriterRoots.OfTheMadeUpContexts with { OwnerByModelsType = TheOwnersOfModelsTypes.In(TheMadeUpCatalogue) },
            WriterRoots.OnlyTheMadeUpContexts));

        private static IReadOnlyList<CatalogueRow> TheMadeUpCatalogue =>
        [
            CatalogueRow.Free(InTheCatalogue(typeof(OwnedAggregateRenumberingItsOwnContextsCog)), "Alpha"),
            CatalogueRow.Free(InTheCatalogue(typeof(OwnedAggregateRenamingAnotherContextsGadget)), "Alpha"),
            CatalogueRow.Free(InTheCatalogue(typeof(OwnedAggregateWithAPart)), "Alpha"),
            CatalogueRow.Free(InTheCatalogue(typeof(PlatformTypeRenamingAContextsGadget)), nameof(OwningContext.Platform)),
            CatalogueRow.Kernel(InTheCatalogue(typeof(KernelTypeRenamingAGadget))),
        ];

        private static string InTheCatalogue(Type type) => type.FullName![(KernelCatalogue.TheModelsRoot.Length + 1)..];
    }
}

namespace Lighthouse.Backend.Models.DataOwnershipFixtures
{
    using Lighthouse.Backend.Modules.DataOwnershipFixtures.Beta;

    internal sealed class OwnedAggregateRenumberingItsOwnContextsCog
    {
        public void Renumber(Cog cog) => cog.Id = 1;
    }

    internal sealed class OwnedAggregateRenamingAnotherContextsGadget
    {
        public void Rename(Gadget gadget) => gadget.Name = "renamed";
    }

    // The catalogue names only the outer type, as it does for every real type.
    internal static class OwnedAggregateWithAPart
    {
        internal sealed class PartRenamingAnotherContextsGadget
        {
            public void Rename(Gadget gadget) => gadget.Name = "renamed";
        }
    }

    internal sealed class PlatformTypeRenamingAContextsGadget
    {
        public void Rename(Gadget gadget) => gadget.Name = "renamed";
    }

    internal sealed class KernelTypeRenamingAGadget
    {
        public void Rename(Gadget gadget) => gadget.Name = "renamed";
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.Alpha
{
    internal static class StoreRoom
    {
        internal sealed class LabelRenumberingItsOwnContextsCog
        {
            public void Renumber(Cog cog) => cog.Id = 1;
        }

        // Two levels deep, so that looking only one type outwards is not enough.
        internal static class Shelf
        {
            internal sealed class LabelRenamingAnotherContextsGadget
            {
                public void Rename(Beta.Gadget gadget) => gadget.Name = "renamed";
            }
        }
    }
}

namespace Lighthouse.Backend.Modules.DataOwnershipFixtures.PlatformLane
{
    internal static class CleaningRound
    {
        internal sealed class StepRenamingAContextsGadget
        {
            public void Rename(Beta.Gadget gadget) => gadget.Name = "renamed";
        }
    }
}
