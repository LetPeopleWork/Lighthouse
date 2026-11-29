using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The eight Terminology words that name the two levels, read from the rows and written back onto the structure.</summary>
    [TestFixture]
    public class TerminologyWordsTest
    {
        private static readonly string[] TheEightKeys = ["team", "teams", "workItem", "workItems", "portfolio", "portfolios", "feature", "features"];

        private static TerminologyEntry Entry(string key, string value, string defaultValue = "Default") => new() { Key = key, Value = value, DefaultValue = defaultValue };

        private static TerminologyWords Words()
            => new(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes"));

        [TestCase("team", true)]
        [TestCase("features", true)]
        [TestCase("Team", false)]
        [TestCase("wip", false)]
        public void Only_the_eight_level_keys_name_a_level_spelled_exactly(string key, bool namesALevel)
        {
            Assert.That(TerminologyWords.NamesALevel(key), Is.EqualTo(namesALevel));
        }

        [Test]
        public void The_words_are_read_from_the_eight_rows_and_a_blank_row_reads_as_its_default()
        {
            var words = TerminologyWords.From([
                Entry("team", "Squad"), Entry("teams", "Squads"), Entry("workItem", "Ticket"), Entry("workItems", "Tickets"),
                Entry("portfolio", "Programme"), Entry("portfolios", "Programmes"), Entry("feature", " ", "Feature"), Entry("features", "Outcomes"),
                Entry("wip", "Load"),
            ]);

            Assert.That(words, Is.EqualTo(new TerminologyWords(
                new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Feature", "Outcomes"))));
        }

        [Test]
        public void Missing_rows_are_refused_naming_each_one()
        {
            var refusal = Assert.Throws<InvalidOperationException>(() => TerminologyWords.From([Entry("team", "Squad"), Entry("teams", "Squads"), Entry("workItem", "Ticket"), Entry("workItems", "Tickets"), Entry("portfolio", "P"), Entry("portfolios", "Ps")]));

            Assert.That(refusal!.Message, Does.Contain("[feature, features]"));
        }

        [Test]
        public void The_words_of_a_structure_are_its_levels_names()
        {
            Assert.That(TerminologyWords.Of(Words().SeedTheStructure()), Is.EqualTo(Words()));
        }

        [TestCase("team", "Squad")]
        [TestCase("teams", "Squads")]
        [TestCase("workItem", "Ticket")]
        [TestCase("workItems", "Tickets")]
        [TestCase("portfolio", "Programme")]
        [TestCase("portfolios", "Programmes")]
        [TestCase("feature", "Outcome")]
        [TestCase("features", "Outcomes")]
        public void Each_level_key_is_answered_with_its_word(string key, string word)
        {
            Assert.That(Words().WordFor(key), Is.EqualTo(word));
        }

        [Test]
        public void A_key_that_names_no_level_has_no_word()
        {
            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => Words().WordFor("wip"));

            Assert.That(refusal!.Message, Does.Contain("NamesALevel"));
        }

        [Test]
        public void An_entry_changes_only_its_own_word_and_a_blank_one_takes_its_default()
        {
            foreach (var key in TheEightKeys)
            {
                var changed = Words().With(Entry(key, "New"));
                var blank = Words().With(Entry(key, "", "Seeded"));

                using (Assert.EnterMultipleScope())
                {
                    foreach (var other in TheEightKeys)
                    {
                        var expected = other == key ? "New" : Words().WordFor(other);
                        Assert.That(changed.WordFor(other), Is.EqualTo(expected), $"{key} changed {other}");
                    }
                    Assert.That(blank.WordFor(key), Is.EqualTo("Seeded"), key);
                }
            }
        }

        [Test]
        public void An_entry_that_names_no_level_changes_nothing()
        {
            Assert.That(Words().With(Entry("wip", "Load")), Is.EqualTo(Words()));
        }

        [Test]
        public void The_words_rename_both_levels_of_a_structure()
        {
            var structure = new TerminologyWords(new TermPair("A", "As"), new TermPair("B", "Bs"), new TermPair("C", "Cs"), new TermPair("D", "Ds")).SeedTheStructure();

            var outcomes = Words().RenameTheLevelsOf(structure);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcomes, Is.EqualTo(new RenameOutcome[] { new RenameOutcome.Renamed(LevelId.Team), new RenameOutcome.Renamed(LevelId.Portfolio) }));
                Assert.That(TerminologyWords.Of(structure), Is.EqualTo(Words()));
            }
        }
    }
}
