using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>An organisation has the level where the work is done and at most one above it, and each is renamed only with all four of its names.</summary>
    [TestFixture]
    public class OrganisationStructureTest
    {
        private static T[] Values<T>(params T[] items) => items;

        private static readonly TermPair Squad = new("Squad", "Squads");
        private static readonly TermPair Ticket = new("Ticket", "Tickets");
        private static readonly TermPair Programme = new("Programme", "Programmes");
        private static readonly TermPair Outcome = new("Outcome", "Outcomes");

        private static OrganisationStructure Seeded() => OrganisationStructure.Seed(Squad, Ticket, Programme, Outcome);

        [Test]
        public void A_seeded_structure_puts_the_Team_level_first_and_the_Portfolio_level_above_it()
        {
            var levels = Seeded().Levels;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels.Select(level => level.Id), Is.EqualTo(new[] { LevelId.Team, LevelId.Portfolio }));
                Assert.That(levels.Select(level => level.Ordinal), Is.EqualTo(Values(1, 2)));
                Assert.That(levels[0].UnitName, Is.EqualTo(Squad));
                Assert.That(levels[0].ItemName, Is.EqualTo(Ticket));
                Assert.That(levels[1].UnitName, Is.EqualTo(Programme));
                Assert.That(levels[1].ItemName, Is.EqualTo(Outcome));
            }
        }

        [Test]
        public void Levels_given_from_the_top_are_held_from_the_one_where_the_work_is_done()
        {
            var structure = new OrganisationStructure([new Level(LevelId.Portfolio, 2, Programme, Outcome), new Level(LevelId.Team, 1, Squad, Ticket)]);

            Assert.That(structure.Levels.Select(level => level.Id), Is.EqualTo(new[] { LevelId.Team, LevelId.Portfolio }));
        }

        [Test]
        public void A_level_above_without_the_level_where_the_work_is_done_is_refused_naming_the_keys_given()
        {
            var refusal = Assert.Throws<ArgumentException>(() => _ = new OrganisationStructure([new Level(LevelId.Portfolio, 2, Programme, Outcome)]));

            Assert.That(refusal!.Message, Does.Contain("first, and any levels above it, each with a key of its own").And.Contain("[Portfolio]").And.Contain("Build a structure through OrganisationStructure.Seed"));
        }

        [Test]
        public void Three_levels_with_the_leaf_first_are_held_in_the_order_they_sit()
        {
            var structure = new OrganisationStructure([
                new Level(LevelId.Portfolio, 3, Programme, Outcome),
                new Level(LevelId.Team, 1, Squad, Ticket),
                new Level(new LevelId(3), 2, Programme, Outcome),
            ]);

            Assert.That(structure.Levels.Select(level => level.Id), Is.EqualTo(new[] { LevelId.Team, new LevelId(3), LevelId.Portfolio }),
                "WHAT: a structure of three levels is not held in the order they sit. WHY: an organization holds as many levels above the Teams as it needs, and a "
                + "level's id never follows its place. HOW: accept any number of levels with the leaf first and order them by place.");
        }

        [Test]
        public void The_level_where_the_work_is_done_alone_is_held()
        {
            var structure = new OrganisationStructure([new Level(LevelId.Team, 1, Squad, Ticket)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(structure.Levels.Select(level => level.Id), Is.EqualTo(new[] { LevelId.Team }));
                Assert.That(structure.Holds(LevelId.Portfolio), Is.False);
            }
        }

        [Test]
        public void A_level_above_given_below_the_level_where_the_work_is_done_is_refused()
        {
            Assert.Throws<ArgumentException>(() => _ = new OrganisationStructure([new Level(LevelId.Portfolio, 1, Programme, Outcome), new Level(LevelId.Team, 2, Squad, Ticket)]));
        }

        [Test]
        public void Adding_a_level_above_while_one_is_held_is_refused_so_no_third_level_appears()
        {
            var structure = Seeded();

            var outcome = structure.AddLevelAbove(new TermPair("Division", "Divisions"), Outcome, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.AlreadyThere()));
                Assert.That(structure.Levels.Select(level => level.UnitName), Is.EqualTo(new[] { Squad, Programme }));
            }
        }

        [Test]
        public void The_level_above_is_removed_only_while_it_holds_no_unit_and_comes_back_on_top_of_the_leaf()
        {
            var structure = Seeded();

            var holding = structure.RemoveLevelAbove(unitsOnIt: 2);
            var removed = structure.RemoveLevelAbove(unitsOnIt: 0);
            var again = structure.RemoveLevelAbove(unitsOnIt: 0);
            var added = structure.AddLevelAbove(new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"), DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(holding, Is.EqualTo(new LevelRemovalOutcome.StillHoldsUnits(2, Programme)));
                Assert.That(removed, Is.EqualTo(new LevelRemovalOutcome.Removed(LevelId.Portfolio)));
                Assert.That(again, Is.EqualTo(new LevelRemovalOutcome.NoLevelAbove()));
                Assert.That(added, Is.EqualTo(new LevelAddOutcome.Added(LevelId.Portfolio)));
                Assert.That(structure.Levels.Select(level => (level.Id, level.Ordinal)), Is.EqualTo(new[] { (LevelId.Team, 1), (LevelId.Portfolio, 2) }));
            }
        }

        [Test]
        public void Two_levels_with_the_same_key_are_refused_naming_both()
        {
            var refusal = Assert.Throws<ArgumentException>(() => _ = new OrganisationStructure([new Level(LevelId.Team, 1, Squad, Ticket), new Level(LevelId.Team, 2, Programme, Outcome)]));

            Assert.That(refusal!.Message, Does.Contain("[Team, Team]"));
        }

        [Test]
        public void Renaming_a_level_changes_its_names_and_keeps_its_place_and_the_other_level()
        {
            var structure = Seeded();
            var newUnit = new TermPair("Crew", "Crews");
            var newItem = new TermPair("Job", "Jobs");

            var outcome = structure.Rename(LevelId.Portfolio, newUnit, newItem);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new RenameOutcome.Renamed(LevelId.Portfolio)));
                Assert.That(structure.Levels[1].UnitName, Is.EqualTo(newUnit));
                Assert.That(structure.Levels[1].ItemName, Is.EqualTo(newItem));
                Assert.That(structure.Levels[1].Ordinal, Is.EqualTo(2));
                Assert.That(structure.Levels[1].Id, Is.EqualTo(LevelId.Portfolio));
                Assert.That(structure.Levels[0].UnitName, Is.EqualTo(Squad));
            }
        }

        [Test]
        public void Renaming_a_level_the_organisation_does_not_have_is_refused_and_changes_nothing()
        {
            var structure = Seeded();
            var division = new LevelId(3);

            var outcome = structure.Rename(division, new TermPair("Crew", "Crews"), new TermPair("Job", "Jobs"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new RenameOutcome.LevelNotFound(division)));
                Assert.That(structure.Levels.Select(level => level.UnitName), Is.EqualTo(new[] { Squad, Programme }));
            }
        }

        [TestCase("", "Crews", "Job", "Jobs", "UnitSingular")]
        [TestCase("Crew", " ", "Job", "Jobs", "UnitPlural")]
        [TestCase("Crew", "Crews", "", "Jobs", "ItemSingular")]
        [TestCase("Crew", "Crews", "Job", "  ", "ItemPlural")]
        public void Renaming_with_an_empty_name_is_refused_naming_the_field_and_changes_nothing(string unitSingular, string unitPlural, string itemSingular, string itemPlural, string field)
        {
            var structure = Seeded();

            var outcome = structure.Rename(LevelId.Team, new TermPair(unitSingular, unitPlural), new TermPair(itemSingular, itemPlural));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<RenameOutcome.NameMissing>());
                Assert.That((outcome as RenameOutcome.NameMissing)?.Fields, Is.EqualTo(new[] { field }));
                Assert.That(structure.Levels[0].UnitName, Is.EqualTo(Squad));
                Assert.That(structure.Levels[0].ItemName, Is.EqualTo(Ticket));
            }
        }

        [Test]
        public void Setting_the_freshness_of_a_level_the_organisation_does_not_have_is_refused_and_changes_nothing()
        {
            var structure = Seeded();
            var division = new LevelId(3);

            var outcome = structure.SetFreshness(division, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new FreshnessOutcome.LevelNotFound(division)));
                Assert.That(structure.Levels.Select(level => level.Freshness), Is.All.Null);
            }
        }
    }
}
