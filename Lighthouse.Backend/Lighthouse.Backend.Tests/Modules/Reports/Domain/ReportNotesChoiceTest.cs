using System.Text.Json.Nodes;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class ReportNotesChoiceTest
    {
        [TestCase(ReportNotesChoice.None, "\"none\"")]
        [TestCase(ReportNotesChoice.WithNames, "\"with-names\"")]
        [TestCase(ReportNotesChoice.WithoutNames, "\"without-names\"")]
        public void Each_choice_is_stored_as_its_own_word_and_read_back_from_it(ReportNotesChoice choice, string stored)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(choice.Stored().ToJsonString(), Is.EqualTo(stored));
                Assert.That(ReportNotesChoiceWords.Read(JsonNode.Parse(stored)), Is.EqualTo(choice));
            }
        }

        [TestCase("null", TestName = "Nothing stored asks for no notes")]
        [TestCase("\"With-Names\"", TestName = "A word written otherwise asks for no notes")]
        [TestCase("1", TestName = "A number asks for no notes")]
        [TestCase("[\"with-names\"]", TestName = "A list asks for no notes")]
        public void What_is_no_word_of_this_version_asks_for_no_notes(string stored)
        {
            Assert.That(ReportNotesChoiceWords.Read(JsonNode.Parse(stored)), Is.EqualTo(ReportNotesChoice.None));
        }
    }
}
