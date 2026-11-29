using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain
{
    /// <summary>The words an instance uses for its owners and its Feature WIP: the configured ones, or the seeded ones where none is set.</summary>
    [TestFixture]
    public class OwnerTermsTest
    {
        private static TerminologyEntry Entry(string key, string value) => new() { Key = key, Value = value };

        [Test]
        public void With_nothing_configured_the_seeded_words_are_used()
        {
            var terms = OwnerTerms.From([]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(terms, Is.EqualTo(new OwnerTerms("Team", "Teams", "Portfolio", "Portfolios", "Feature", "WIP")));
                Assert.That(terms.FeatureWip, Is.EqualTo("Feature WIP"));
            }
        }

        [Test]
        public void The_configured_words_are_used_and_the_Feature_WIP_joins_two_of_them()
        {
            var terms = OwnerTerms.From([
                Entry("team", "Squad"), Entry("teams", "Squads"), Entry("portfolio", "Programme"), Entry("portfolios", "Programmes"),
                Entry("feature", "Outcome"), Entry("wip", "Load"),
            ]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(terms, Is.EqualTo(new OwnerTerms("Squad", "Squads", "Programme", "Programmes", "Outcome", "Load")));
                Assert.That(terms.FeatureWip, Is.EqualTo("Outcome Load"));
            }
        }

        [Test]
        public void A_blank_word_reads_as_the_seeded_one_and_the_first_of_a_repeated_key_wins()
        {
            var terms = OwnerTerms.From([Entry("wip", "  "), Entry("feature", "Outcome"), Entry("feature", "Goal")]);

            Assert.That(terms.FeatureWip, Is.EqualTo("Outcome WIP"));
        }

        [Test]
        public void The_plural_follows_who_holds_the_default()
        {
            var terms = OwnerTerms.Seeded;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(terms.PluralFor(DefaultHeldFor.Teams), Is.EqualTo("Teams"));
                Assert.That(terms.PluralFor(DefaultHeldFor.Portfolios), Is.EqualTo("Portfolios"));
            }
        }

        [TestCase("Teams", "Teams'")]
        [TestCase("Staff", "Staff's")]
        public void A_possessive_of_a_plural_adds_an_apostrophe_or_an_apostrophe_s(string plural, string expected)
            => Assert.That(OwnerTerms.PossessiveOfPlural(plural), Is.EqualTo(expected));
    }
}
