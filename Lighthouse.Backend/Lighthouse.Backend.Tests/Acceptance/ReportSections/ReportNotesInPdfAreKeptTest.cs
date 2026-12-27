namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// What a report's row holds about printing its notes: the words other versions of Lighthouse read, and whatever a later
    /// version stored, which reads as no notes and stays until somebody chooses again.
    /// </summary>
    [TestFixture]
    public class ReportNotesInPdfAreKeptTest : ReportNotesInPdfAtThePortTest
    {
        private static readonly string[] TheThreeWords = ["\"with-names\"", "\"without-names\"", "\"none\""];

        [Test]
        public async Task The_choice_is_stored_in_words_other_versions_read()
        {
            await GivenTheUnits();
            var created = await WhenOneIsCreated(ANewReport("WITH_NAMES"));
            var id = await TheOnlyReportOf(1, 7, created);
            var stored = new List<string> { await TheStoredNotesChoice(id) };

            var withoutNames = await WhenItIsEdited(id, AnEdit(TokenIn(await WhenItIsRead(1, 7, id)), "WITHOUT_NAMES"));
            stored.Add(await TheStoredNotesChoice(id));
            await WhenItIsEdited(id, AnEdit(TokenIn(withoutNames), "NONE"));
            stored.Add(await TheStoredNotesChoice(id));

            Assert.That(stored, Is.EqualTo(TheThreeWords), $"WHAT: with names, without names and off, the row holds {string.Join(", ", stored)}. WHY: a version before or after this one reads the same row, so a stored word never changes. HOW: store with-names, without-names and none.");
        }

        [TestCase("\"with-initials\"", TestName = "A notes choice this version has no word for prints no notes and stays until somebody chooses again")]
        [TestCase("""{"with":"initials"}""", TestName = "A notes choice of another shape prints no notes and stays until somebody chooses again")]
        public async Task A_choice_of_a_later_version_reads_as_no_notes_and_stays(string later)
        {
            await GivenTheUnits(AReportFromBefore());
            await GivenTheStoredNotesChoice(1, later);

            var opened = await WhenItIsRead(1, 7, 1);
            var renamed = await WhenItIsEdited(1, AnEdit(StoredToken));
            var storedAfterTheRename = await TheStoredNotesChoice(1);
            var chosen = await WhenItIsEdited(1, AnEdit(TokenIn(renamed), "WITH_NAMES"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That((NotesChoiceIn(opened), NotesChoiceIn(renamed)), Is.EqualTo(("NONE", "NONE")), "WHAT: the report opens, or reads after a rename, as something else than no notes. WHY: nobody can be sure what the unknown choice asks for, and no stored value may stop a report from opening. HOW: read what is no known word as NONE.");
                Assert.That(storedAfterTheRename, Is.EqualTo(later), "WHAT: the rename changed the stored choice. WHY: the caller was never shown it. HOW: write the choice only when an edit names it.");
                Assert.That(NotesChoiceIn(chosen), Is.EqualTo("WITH_NAMES"), "WHAT: the new choice is not what the reader gets. WHY: somebody chose again, so the unknown value has served. HOW: put the choice asked for in its place.");
            }
        }
    }
}
