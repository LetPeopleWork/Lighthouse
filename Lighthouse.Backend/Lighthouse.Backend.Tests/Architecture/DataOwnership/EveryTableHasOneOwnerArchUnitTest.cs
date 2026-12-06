namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Every table of the database has one named owner context, so the contexts can be split later without guessing who holds what.
    /// The check reads the entity types of the database model (no connection is opened) and the TableOwnership catalogue, and fails
    /// both ways: a table nobody owns, a table claimed twice, an entry that names no table, and a table that lives in one context's
    /// module but is owned by another.
    /// </summary>
    [TestFixture]
    public class EveryTableHasOneOwnerArchUnitTest
    {
        [Test]
        public void EveryTableOfTheDatabaseHasExactlyOneOwner_AndEveryCatalogueEntryNamesATable()
        {
            var tables = TheDatabaseAndItsCatalogue.MappedTables();
            var catalogue = TheDatabaseAndItsCatalogue.Catalogue();

            var findings = TableOwnershipRule.Findings(tables, catalogue);

            ThenNothingIsUnownedClaimedTwiceOrOrphaned(findings);
        }

        [TestCase("FeaturePortfolio")]
        [TestCase("DeliveryFeature")]
        [TestCase("Lighthouse.Backend.Models.FeatureWork")]
        public void TheTablesTheCheckReads_IncludeTheJoinTablesAndTheTableWithoutASet(string key)
        {
            var tables = TheDatabaseAndItsCatalogue.MappedTables();

            Assert.That(tables.Select(table => table.Key), Does.Contain(key),
                $"The ownership check does not see the table {key}, so it could never be unowned without anyone noticing. Read every entity type of the database model, shared join types included, by its table's name.");
        }

        [Test]
        public void ATableThatIsInTheModelButNotInTheCatalogue_IsNamedAsUnowned()
        {
            var catalogue = new[] { new OwnerEntry(MadeUpTables.ALedgerInTheAlphaModule.Key, "Alpha") };

            var findings = TableOwnershipRule.Findings([MadeUpTables.ABookshelf, MadeUpTables.ALedgerInTheAlphaModule], catalogue);

            ThenExactlyTheseAreNamed(findings, [MadeUpTables.ABookshelf.Key], "has no owner");
        }

        [Test]
        public void ACatalogueEntryThatNamesNoTable_IsNamedAsOrphaned()
        {
            var catalogue = new[] { new OwnerEntry(MadeUpTables.ABookshelf.Key, "Shop"), new OwnerEntry("Shop.Domain.Scroll", "Shop") };

            var findings = TableOwnershipRule.Findings([MadeUpTables.ABookshelf], catalogue);

            ThenExactlyTheseAreNamed(findings, ["Shop.Domain.Scroll"], "no table of the database model");
        }

        [Test]
        public void ATableClaimedByTwoEntries_IsNamedAsClaimedTwice()
        {
            var catalogue = new[] { new OwnerEntry(MadeUpTables.ABookshelf.Key, "Shop"), new OwnerEntry(MadeUpTables.ABookshelf.Key, "Library") };

            var findings = TableOwnershipRule.Findings([MadeUpTables.ABookshelf], catalogue);

            ThenExactlyTheseAreNamed(findings, [MadeUpTables.ABookshelf.Key], "claimed by 2 entries");
        }

        [Test]
        public void AnEntityInOneModulesDomain_OwnedByAnotherContext_IsNamedAsDisagreeing()
        {
            var catalogue = new[] { new OwnerEntry(MadeUpTables.ALedgerInTheAlphaModule.Key, "Beta"), new OwnerEntry(MadeUpTables.AnEntityOutsideEveryModule.Key, "Platform") };

            var findings = TableOwnershipRule.Findings([MadeUpTables.ALedgerInTheAlphaModule, MadeUpTables.AnEntityOutsideEveryModule], catalogue);

            ThenExactlyTheseAreNamed(findings, [MadeUpTables.ALedgerInTheAlphaModule.Key], "lives in the Alpha module but is owned by Beta");
        }

        [Test]
        public void AnEntityInTheForecastingDomain_OwnedByWorkItems_IsNamedAsDisagreeing()
        {
            var leafCapacity = TheDatabaseAndItsCatalogue.MappedTables().Single(table => table.Key.EndsWith(".LeafCapacity", StringComparison.Ordinal));

            var findings = TableOwnershipRule.Findings([leafCapacity], [new OwnerEntry(leafCapacity.Key, "WorkItems")]);

            ThenExactlyTheseAreNamed(findings, [leafCapacity.Key], "lives in the Forecasting module but is owned by WorkItems");
        }

        [Test]
        public void TablesWithOneOwnerEach_AndEntitiesOutsideEveryModule_AreNotNamed()
        {
            var catalogue = new[]
            {
                new OwnerEntry(MadeUpTables.ABookshelf.Key, "Shop"),
                new OwnerEntry(MadeUpTables.ALedgerInTheAlphaModule.Key, "Alpha"),
                new OwnerEntry(MadeUpTables.AnEntityOutsideEveryModule.Key, "Platform"),
            };

            var findings = TableOwnershipRule.Findings([MadeUpTables.ABookshelf, MadeUpTables.ALedgerInTheAlphaModule, MadeUpTables.AnEntityOutsideEveryModule], catalogue);

            ThenNothingIsUnownedClaimedTwiceOrOrphaned(findings);
        }

        private static void ThenNothingIsUnownedClaimedTwiceOrOrphaned(IReadOnlyList<string> findings)
        {
            Assert.That(findings, Is.Empty,
                $"The ownership catalogue and the database model disagree:{Environment.NewLine}{string.Join(Environment.NewLine, findings)}{Environment.NewLine}Every table needs exactly one entry in TableOwnership, and every entry needs a table.");
        }

        private static void ThenExactlyTheseAreNamed(IReadOnlyList<string> findings, string[] expectedNamed, string expectedReason)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(findings, Has.Count.EqualTo(expectedNamed.Length), $"The check named {findings.Count} problems where {expectedNamed.Length} were planted: {string.Join(" | ", findings)}");
                Assert.That(findings.Select(finding => finding.Split(' ')[0]), Is.EquivalentTo(expectedNamed), "The check named other tables than the planted one. It must name each offender by its table.");
                Assert.That(findings, Has.All.Contains(expectedReason), "The check names the table but not the kind of problem. The message must say why it offends.");
            }
        }
    }
}
