using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Contracts
{
    /// <summary>The words and places of the levels, as read from a built structure or from the one before the levels were built.</summary>
    [TestFixture]
    public class StructureReadTest
    {
        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly int[] FiveDownToOne = [5, 4, 3, 2, 1];

        private static StructureRead.Migrated ThreeLevels() => new(new OrganisationStructureView(
        [
            new LevelView(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks"),
            new LevelView(LevelId.Portfolio, 2, "Program", "Programs", "Feature", "Features"),
            new LevelView(Programs, 3, "Initiative", "Initiatives", "Theme", "Themes"),
        ]));

        [TestCase(1, "Team", "Teams")]
        [TestCase(2, "Portfolio", "Portfolios")]
        [TestCase(7, "Portfolio", "Portfolios")]
        public void Before_the_levels_are_built_a_level_is_a_Team_or_a_Portfolio(int level, string singular, string plural)
        {
            var read = new StructureRead.NotMigrated();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.UnitSingularOf(LevelId.FromNumber(level)), Is.EqualTo(singular));
                Assert.That(read.UnitPluralOf(LevelId.FromNumber(level)), Is.EqualTo(plural));
            }
        }

        [Test]
        public void A_built_level_speaks_in_the_words_the_organisation_gave_it()
        {
            var read = ThreeLevels();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.UnitSingularOf(Programs), Is.EqualTo("Initiative"));
                Assert.That(read.UnitPluralOf(Programs), Is.EqualTo("Initiatives"));
                Assert.That(read.UnitSingularOf(LevelId.Team), Is.EqualTo("Squad"));
                Assert.That(read.UnitPluralOf(LevelId.Team), Is.EqualTo("Squads"));
            }
        }

        [Test]
        public void From_the_leaf_up_a_level_nobody_holds_comes_last_and_units_of_one_level_keep_their_order()
        {
            UnitId[] units = [new(LevelId.FromNumber(9), 1), new(Programs, 2), UnitId.ForPortfolio(4), UnitId.ForPortfolio(3), UnitId.ForTeam(5)];

            var ordered = ThreeLevels().FromTheLeafUp(units, unit => unit.Level);

            Assert.That(ordered.Select(unit => unit.Number), Is.EqualTo(FiveDownToOne));
        }

        [Test]
        public void A_level_the_structure_does_not_hold_falls_back_to_the_words_before_the_levels_were_built()
        {
            var read = ThreeLevels();
            var missing = LevelId.FromNumber(9);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.UnitSingularOf(missing), Is.EqualTo("Portfolio"));
                Assert.That(read.UnitPluralOf(missing), Is.EqualTo("Portfolios"));
            }
        }

        [Test]
        public void A_built_structure_knows_the_level_above_each_level_and_which_one_sits_right_above_the_leaf_units()
        {
            var read = ThreeLevels();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.LevelAbove(LevelId.Team), Is.EqualTo(LevelId.Portfolio));
                Assert.That(read.LevelAbove(LevelId.Portfolio), Is.EqualTo(Programs));
                Assert.That(read.LevelAbove(Programs), Is.Null);
                Assert.That(read.LevelAbove(LevelId.FromNumber(9)), Is.Null);
                Assert.That(read.LevelRightAboveTheLeafUnits, Is.EqualTo(LevelId.Portfolio));
                Assert.That(read.IsRightAboveTheLeaf(LevelId.Portfolio), Is.True);
                Assert.That(read.IsRightAboveTheLeaf(Programs), Is.False);
                Assert.That(read.IsRightAboveTheLeaf(LevelId.FromNumber(9)), Is.False);
            }
        }

        [Test]
        public void Before_the_levels_are_built_the_Teams_sit_on_the_leaf_place_and_the_Portfolios_right_above_it()
        {
            var read = new StructureRead.NotMigrated();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.PositionOf(LevelId.Team), Is.EqualTo(LevelPosition.Leaf));
                Assert.That(read.PositionOf(LevelId.Portfolio), Is.EqualTo(LevelPosition.RightAboveTheLeaf));
                Assert.That(read.PositionOf(Programs), Is.Null);
                Assert.That(read.LevelAt(LevelPosition.Leaf), Is.EqualTo(LevelId.Team));
                Assert.That(read.LevelAt(LevelPosition.RightAboveTheLeaf), Is.EqualTo(LevelId.Portfolio));
                Assert.That(read.LevelAt(LevelPosition.At(3)), Is.Null);
                Assert.That(read.LevelRightAboveTheLeafUnits, Is.EqualTo(LevelId.Portfolio));
                Assert.That(read.IsRightAboveTheLeaf(LevelId.Portfolio), Is.True);
                Assert.That(read.IsRightAboveTheLeaf(LevelId.Team), Is.False);
                Assert.That(read.LevelAbove(LevelId.Team), Is.Null);
            }
        }

        [Test]
        public async Task Before_the_levels_are_built_the_Teams_count_on_the_leaf_place_and_the_Portfolios_right_above_it()
        {
            var read = new StructureRead.NotMigrated(TeamCount: 4, PortfolioCount: 7);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await read.UnitCountOf(LevelId.Team, CancellationToken.None), Is.EqualTo(4));
                Assert.That(await read.UnitCountOf(LevelId.Portfolio, CancellationToken.None), Is.EqualTo(7));
                Assert.That(await read.UnitCountOf(Programs, CancellationToken.None), Is.Null);
            }
        }

        [Test]
        public void A_built_structure_knows_where_each_level_sits_and_which_level_sits_on_a_place()
        {
            var read = ThreeLevels();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.PositionOf(LevelId.Team), Is.EqualTo(LevelPosition.Leaf));
                Assert.That(read.PositionOf(Programs), Is.EqualTo(LevelPosition.At(3)));
                Assert.That(read.PositionOf(LevelId.FromNumber(9)), Is.Null);
                Assert.That(read.LevelAt(LevelPosition.Leaf), Is.EqualTo(LevelId.Team));
                Assert.That(read.LevelAt(LevelPosition.At(3)), Is.EqualTo(Programs));
                Assert.That(read.LevelAt(LevelPosition.At(4)), Is.Null);
            }
        }

        [Test]
        public async Task A_built_structure_counts_the_units_of_a_level_it_holds_and_of_no_other()
        {
            var read = new StructureRead.Migrated(new OrganisationStructureView(
            [
                new LevelView(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks") { UnitCount = 4 },
            ]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await read.UnitCountOf(LevelId.Team, CancellationToken.None), Is.EqualTo(4));
                Assert.That(await read.UnitCountOf(LevelId.Portfolio, CancellationToken.None), Is.Null);
            }
        }

        [Test]
        public async Task A_query_that_answers_nothing_reads_as_no_structure_built_yet()
        {
            var read = await StructureRead.Of(null, CancellationToken.None);

            Assert.That(read, Is.TypeOf<StructureRead.NotMigrated>());
        }
    }
}
