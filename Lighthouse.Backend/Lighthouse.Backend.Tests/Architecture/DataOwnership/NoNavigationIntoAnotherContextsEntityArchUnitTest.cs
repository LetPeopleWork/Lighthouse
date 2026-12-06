namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// No entity navigates into an entity that another context owns. Read from the database model, built from the mapping code with no
    /// connection: every navigation and skip navigation counts, private and field-backed ones too, and so does every property, private ones included,
    /// of an entity type that the model does not map but that returns another context's entity. The owner of each entity comes from
    /// the table ownership catalogue. Today's offenders are listed by name as "Type.Navigation" in the static list Offenders of
    /// NavigationsIntoAnotherContext and compared with the model both ways: a navigation not on the list fails and is named, and a
    /// listed navigation that is gone fails until it is deleted, so the list only shrinks. The same rule runs on a made-up model, one
    /// planted navigation per way of navigating, so a rule that names nothing cannot pass.
    /// </summary>
    [TestFixture]
    public class NoNavigationIntoAnotherContextsEntityArchUnitTest
    {
        private static readonly Lazy<IReadOnlyList<string>> TheRealOffendersOnce = new(
            () => NavigationIntoAnotherContextRule.Offenders(TheRealDatabaseModelAndItsBaseline.Model(), TheOwnersOfTheRealTables.ByEntity()));

        [Test]
        public void EveryNavigationIntoAnotherContextsEntity_IsOnTheBaseline_AndEveryListedNavigationStillExists()
        {
            TheNavigationBaselineComparison.AssertListMatches(TheRealOffendersOnce.Value, TheRealDatabaseModelAndItsBaseline.Baseline());
        }

        [TestCase("Crate.Pallet")]
        [TestCase("Pallet.HiddenCrate")]
        [TestCase("Crate.Forklifts")]
        [TestCase("Forklift.Crates")]
        [TestCase("Crate.PalletsOnTheSide")]
        [TestCase("Crate.PalletsKeptQuietly")]
        public void ANavigationIntoAnotherContextsEntity_IsNamedAsTypeAndNavigation(string plantedNavigation)
        {
            var named = TheMadeUpDatabaseModel.Offenders();

            Assert.That(
                named,
                Does.Contain(plantedNavigation),
                $"WHAT: the rule did not name {plantedNavigation} (it named: {string.Join(", ", named)}). WHY: a way of navigating the rule cannot see is a way to couple two contexts unnoticed. HOW: read this kind of navigation, mapped or not, public or hidden, and name it as Type.Navigation.");
        }

        [Test]
        public void ANavigationWithinOneContext_MappedOrNot_IsNotNamed()
        {
            var named = TheMadeUpDatabaseModel.Offenders();

            Assert.That(
                named,
                Does.Not.Contain("Crate.Label").And.Not.Contain("Crate.Labels"),
                "WHAT: the rule named a navigation between two entities of the same context. WHY: a rule that names these fails the build for what the design allows. HOW: compare the owners of the two entities and name only the pairs whose owners differ.");
        }

        [Test]
        public void AnUnlistedNavigationIntoAnotherContextsEntity_FailsTheListComparisonNamingTypeAndNavigation()
        {
            var failure = Assert.Throws<AssertionException>(() => TheNavigationBaselineComparison.AssertListMatches(TheMadeUpDatabaseModel.Offenders(), []));

            Assert.That(
                failure.Message,
                Does.Contain("Crate.Pallet"),
                "WHAT: the failure for an unlisted navigation does not name the type and the navigation. WHY: the maintainer must see what to remove without reading the model. HOW: name each offender as 'Type.Navigation'.");
        }

        [Test]
        public void AListedNavigationThatNoLongerExists_FailsTheListComparisonNamingIt()
        {
            const string staleEntry = "Crate.GoneLongAgo";
            var listedAsToday = TheMadeUpDatabaseModel.Offenders().Append(staleEntry);

            var failure = Assert.Throws<AssertionException>(() => TheNavigationBaselineComparison.AssertListMatches(TheMadeUpDatabaseModel.Offenders(), listedAsToday));

            Assert.That(
                failure.Message,
                Does.Contain(staleEntry),
                "WHAT: a listed navigation that is gone is not named. WHY: a list that never shrinks hides the progress and the next regression. HOW: fail on a listed entry that the model no longer offends, and name it.");
        }
    }
}
