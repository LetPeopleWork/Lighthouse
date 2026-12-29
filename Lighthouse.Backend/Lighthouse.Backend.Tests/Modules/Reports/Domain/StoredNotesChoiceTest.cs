using System.Text.Json;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class StoredNotesChoiceTest
    {
        private const string WithoutAChoice = """{ "range": {"daysBack":90}, "theme":"d\u00e4rk" }""";

        private const string WithAWordOfALaterVersion = """{"notesInPdf":"with-initials","range":{"daysBack":90}}""";

        [TestCase(ReportNotesChoice.None, "none")]
        [TestCase(ReportNotesChoice.WithNames, "with-names")]
        [TestCase(ReportNotesChoice.WithoutNames, "without-names")]
        public void A_choice_is_written_as_one_more_member_and_read_back(ReportNotesChoice choice, string word)
        {
            var written = StoredNotesChoice.Written("""{"range":{"daysBack":90}}""", choice);

            Assert.That((written, StoredNotesChoice.Read(written)), Is.EqualTo(($$"""{"range":{"daysBack":90},"notesInPdf":"{{word}}"}""", choice)));
        }

        [TestCase(WithoutAChoice)]
        [TestCase(WithAWordOfALaterVersion)]
        public void Without_a_choice_the_stored_text_stays_to_the_letter_and_reads_as_no_notes(string stored)
        {
            Assert.That((StoredNotesChoice.Written(stored, null), StoredNotesChoice.Read(stored)), Is.EqualTo((stored, ReportNotesChoice.None)));
        }

        [Test]
        public void A_choice_takes_the_place_of_a_word_a_later_version_stored()
        {
            Assert.That(StoredNotesChoice.Written(WithAWordOfALaterVersion, ReportNotesChoice.WithNames), Is.EqualTo("""{"notesInPdf":"with-names","range":{"daysBack":90}}"""));
        }

        [Test]
        public void A_choice_is_not_written_into_a_payload_that_is_no_object()
        {
            Assert.That(() => StoredNotesChoice.Written("[]", ReportNotesChoice.WithNames), Throws.InstanceOf<JsonException>());
        }
    }
}
