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

            Assert.That(refusal!.Message, Does.Contain("[feature, features]").And.Contain("start the application again so it seeds them"));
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

            Assert.That(refusal!.Message, Does.Contain("Only the keys [team, teams, workItem, workItems, portfolio, portfolios, feature, features] name a level; ask NamesALevel first."));
        }

        [Test]
        public void Each_level_names_its_own_four_keys()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TerminologyWords.KeysOf(LevelId.Team), Is.EqualTo(TheEightKeys[..4]));
                Assert.That(TerminologyWords.KeysOf(LevelId.Portfolio), Is.EqualTo(TheEightKeys[4..]));
            }
        }

        [Test]
        public void A_level_the_organisation_does_not_have_has_no_keys()
        {
            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => TerminologyWords.KeysOf(new LevelId(3)));

            Assert.That(refusal!.Message, Does.Contain("Only the levels Team and Portfolio have Terminology rows.").And.Contain("Actual value was 3."));
        }

        [Test]
        public void A_structure_with_only_the_leaf_level_has_no_words_for_the_level_above()
        {
            var words = TerminologyWords.Of(new OrganisationStructure([new Level(LevelId.Team, 1, new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"))]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(words.Team, Is.EqualTo(new TermPair("Squad", "Squads")));
                Assert.That(words.Portfolio, Is.Null);
                Assert.That(words.Feature, Is.Null);
            }
        }

        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void Only_the_leaf_level_and_level_2_have_Terminology_rows(int level, bool hasRows)
        {
            Assert.That(TerminologyWords.HasRowsFor(LevelId.FromNumber(level)), Is.EqualTo(hasRows));
        }

        [Test]
        public void The_level_above_is_added_back_in_the_default_words_of_its_rows_whatever_they_were_set_to()
        {
            var names = TerminologyWords.SeededLevelAbove([
                Entry("portfolio", "Programme", "Portfolio"),
                Entry("portfolios", "Programmes", "Portfolios"),
                Entry("feature", "Outcome", "Feature"),
                Entry("features", "Outcomes", "Features"),
            ]);

            Assert.That(names, Is.EqualTo(new LevelNames("Portfolio", "Portfolios", "Feature", "Features")));
        }
    }
}
