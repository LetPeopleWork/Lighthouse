using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>
    /// A named level is added only on top: it takes the highest id held plus one on the next place, every level
    /// held keeps its id and place, and a refused add leaves the levels as they were.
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

        private static readonly int[] IdSpacings = [1, 2, 3, 7];

        /// <summary>One to eight levels, the leaf first, the ids spaced as if levels in between had been removed.</summary>
        private static IEnumerable<TestCaseData> HeldStructures()
        {
            foreach (var count in Enumerable.Range(1, 8))
            {
                foreach (var spacing in IdSpacings)
                {
                    yield return new TestCaseData(count, spacing)
                        .SetName($"An_add_on_top_of_{count}_levels_with_ids_{spacing}_apart_keeps_every_held_level_as_it_was");
                }
            }
        }

        private static OrganisationStructure Holding(int count, int spacing)
            => new(Enumerable.Range(0, count)
                .Select(place => new Level(LevelId.FromNumber(1 + (place * spacing)), place + 1, new TermPair($"Unit{place}", $"Units{place}"), new TermPair($"Item{place}", $"Items{place}")))
                .ToList());

        /// <summary>L3: the new level takes the highest id held plus one on the next place; no held level moves or is renumbered.</summary>
        [TestCaseSource(nameof(HeldStructures))]
        public void An_add_on_top_gives_the_new_level_the_highest_id_plus_one_on_the_next_place_and_moves_no_held_level(int count, int spacing)
        {
            var structure = Holding(count, spacing);
            var held = structure.Levels.Select(level => (Id: level.Id.ToNumber(), level.Ordinal, Unit: level.UnitName.Plural)).ToList();
            var expected = held.Append((Id: held.Max(level => level.Id) + 1, Ordinal: count + 1, Unit: "Programs")).ToList();

            var outcome = structure.AddLevelOnTop(Program, Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.FromNumber(held.Max(level => level.Id) + 1))));
                Assert.That(structure.Levels.Select(level => (Id: level.Id.ToNumber(), level.Ordinal, Unit: level.UnitName.Plural)), Is.EqualTo(expected),
                    "A level added on top moved, renumbered or reused the id of a level that was held.");
            }
        }

        [Test]
        public void A_level_added_to_two_levels_sits_on_top_and_the_level_right_above_the_leaf_stays_the_same()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelOnTop(new TermPair("  Program ", " Programs  "), Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.FromNumber(3))));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Initiatives | 3@3 Programs"));
                Assert.That(structure.RightAboveTheLeaf, Is.EqualTo(LevelId.Portfolio));
                Assert.That(structure.Top, Is.EqualTo(LevelId.FromNumber(3)));
                Assert.That(structure.Levels[2].UnitName.Singular, Is.EqualTo("Program"));
            }
        }

        [Test]
        public void A_new_level_takes_the_highest_id_held_plus_one_even_when_lower_ids_are_free()
        {
            var structure = new OrganisationStructure([new Level(LevelId.Team, 1, Squad, Ticket), new Level(LevelId.FromNumber(5), 2, Initiative, Outcome)]);

            var outcome = structure.AddLevelOnTop(Program, Change, LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

            Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.FromNumber(6))));
        }

        [Test]
        public void A_level_with_blank_names_is_refused_naming_every_blank_one_and_nothing_changes()
        {
            var structure = SquadsAndInitiatives();

            var outcome = structure.AddLevelOnTop(new TermPair("Program", " "), new TermPair("", "Changes"), LevelAllowance.AnyNumber, DataFreshness.NewInstallDefault);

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

            var outcome = structure.AddLevelOnTop(Program, Change, LevelAllowance.TwoLevels, DataFreshness.NewInstallDefault);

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

            var outcome = structure.AddLevelOnTop(Program, Change, LevelAllowance.TwoLevels, DataFreshness.NewInstallDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new LevelAddOutcome.Added(LevelId.Portfolio)));
                Assert.That(Shape(structure), Is.EqualTo("1@1 Squads | 2@2 Programs"));
            }
        }

        [Test]
        public void An_add_without_an_allowance_is_a_programming_error()
        {
            Assert.Throws<ArgumentNullException>(() => SquadsAndInitiatives().AddLevelOnTop(Program, Change, null!, DataFreshness.NewInstallDefault));
        }

        [Test]
        public void With_only_the_leaf_level_no_level_sits_right_above_it()
        {
            Assert.That(OnlySquads().RightAboveTheLeaf, Is.Null);
        }
    }
}
