using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>
    /// A named level goes directly above the level it is added above: every level higher up moves up one place and
    /// keeps its id, the new level takes the highest id held plus one, and a refused add leaves the levels as they were.
    /// </summary>
    [TestFixture]
    public class OrganisationStructureAddAnywhereTest
    {
        private static readonly string[] TheUnitPluralAndTheItemSingular = ["UnitPlural", "ItemSingular"];

        private static readonly TermPair Squad = new("Squad", "Squads");
        private static readonly TermPair Ticket = new("Ticket", "Tickets");
        private static readonly TermPair Initiative = new("Initiative", "Initiatives");
        private static readonly TermPair Outcome = new("Outcome", "Outcomes");
        private static readonly TermPair Program = new("Program", "Programs");
        private static readonly TermPair Change = new("Change", "Changes");

        private static OrganisationStructure SquadsAndInitiatives() => OrganisationStructure.Seed(Squad, Ticket, Initiative, Outcome);

        private static OrganisationStructure OnlySquads() => new([new Level(LevelId.Team, 1, Squad, Ticket)]);

        private static string Shape(OrganisationStructure structure)
            => string.Join(" | ", structure.Levels.Select(level => $"{level.Id.ToNumber()}@{level.Ordinal} {level.UnitName.Plural}"));

        [Test]
        public void A_level_added_above_the_leaf_level_moves_every_level_above_it_up_one_place_and_sits_right_above_the_leaf()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelAbove(LevelId.Team, new TermPair("  Program ", " Programs  "), Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.FromNumber(3))));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 3@2 Programs | 2@3 Initiatives"));
                Assert.That(structure.RightAboveTheLeaf, Is.EqualTo(LevelId.FromNumber(3)));
                Assert.That(structure.Top, Is.EqualTo(LevelId.Portfolio));
                Assert.That(structure.Levels[1].UnitName.Singular, Is.EqualTo("Program"));
            }
        }

        [Test]
        public void A_level_added_above_the_top_level_goes_on_top_and_moves_nothing()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelAbove(LevelId.Portfolio, Program, Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.FromNumber(3))));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Initiatives | 3@3 Programs"));
                Assert.That(structure.RightAboveTheLeaf, Is.EqualTo(LevelId.Portfolio));
            }
        }

        [Test]
        public void A_new_level_takes_the_highest_id_held_plus_one_even_when_lower_ids_are_free()
        {
            var structure = new OrganisationStructure([new Level(LevelId.Team, 1, Squad, Ticket), new Level(LevelId.FromNumber(5), 2, Initiative, Outcome)]);

            var outcome = structure.AddLevelAbove(LevelId.FromNumber(5), Program, Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.FromNumber(6))));
        }

        [Test]
        public void A_level_added_above_a_level_the_structure_does_not_hold_is_not_found_and_nothing_changes()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelAbove(LevelId.FromNumber(9), Program, Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.NotFound(LevelId.FromNumber(9))));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Initiatives"));
            }
        }

        [Test]
        public void A_level_with_blank_names_is_refused_naming_every_blank_one_and_nothing_changes()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelAbove(LevelId.Team, new TermPair("Program", " "), new TermPair("", "Changes"), LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelAddOutcome.NameMissing>());
                Assert.That(((LevelAddOutcome.NameMissing)outcome).Fields, Is.EqualTo(TheUnitPluralAndTheItemSingular));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Initiatives"));
            }
        }

        [Test]
        public void Without_Premium_a_third_level_is_refused_and_nothing_changes()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelAbove(LevelId.Team, Program, Change, LevelAllowance.TwoLevels, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelAddOutcome.NeedsPremium>());
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Initiatives"));
            }
        }

        [Test]
        public void Without_Premium_a_second_level_is_still_added()
        {
            var structure = OnlySquads();

            var outcome = structure.AddLevelAbove(LevelId.Team, Program, Change, LevelAllowance.TwoLevels, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.Portfolio)));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Programs"));
            }
        }

        [Test]
        public void An_add_without_an_allowance_is_a_programming_error()
        {
            Assert.Throws<ArgumentNullException>(() => SquadsAndInitiatives().AddLevelAbove(LevelId.Team, Program, Change, null!, DataFreshness.NewInstallDefault));
        }

        [Test]
        public void With_only_the_leaf_level_no_level_sits_right_above_it()
        {
            Assert.That(OnlySquads().RightAboveTheLeaf, Is.Null);
        }
    }
}
