using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// Reading and writing the notes of a report over the GraphQL schema, on any level: who may do it, whose name a note
    /// carries, what a reader may change, and how each refusal reaches the client. The rules of notes themselves are
    /// proven where the notes are written.
    /// </summary>
    [TestFixture]
    public class ReportNotesOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string NoteFields = "id text createdOn lastEditedOn authorDisplayName canModify";

        private const string NotesOfOneReport =
            "query ReportNotes($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { notes { " + NoteFields + " } } refusal { reason earliestStart } } } }";

        private const string NotesOfTwoReports =
            "query TwoReports($level: Int!, $number: Int!) { unit(level: $level, number: $number) { first: report(id: 1) { report { notes { text canModify } } } second: report(id: 2) { report { notes { text canModify } } } } }";

        private const string AddOne =
            "mutation AddReportNote($unit: UnitKey!, $reportId: Int!, $text: String!) { addReportNote(unit: $unit, reportId: $reportId, text: $text) { note { " + NoteFields + " } refusal { reason earliestStart } } }";

        private const string EditOne =
            "mutation EditReportNote($unit: UnitKey!, $reportId: Int!, $noteId: Int!, $text: String!) { editReportNote(unit: $unit, reportId: $reportId, noteId: $noteId, text: $text) { note { " + NoteFields + " } refusal { reason earliestStart } } }";

        private const string DeleteOne =
            "mutation DeleteReportNote($unit: UnitKey!, $reportId: Int!, $noteId: Int!) { deleteReportNote(unit: $unit, reportId: $reportId, noteId: $noteId) { refusal { reason earliestStart } } }";

        private const int ANumberNothingHas = 987_654;

        private const string Deleted = """{"data":{"deleteReportNote":{"refusal":null}}}""";

        // Signing in copies the name the principal carries onto the profile, so these two carry theirs.
        private static readonly ClaimsPrincipal InesByName = Named("oidc|ines-moreau", "Ines Moreau");

        private static readonly ClaimsPrincipal AlexByName = Named("oidc|alex-chen", "Alex Chen");

        [Test]
        public async Task Someone_who_may_change_a_unit_writes_changes_and_removes_notes_on_any_level()
        {
            // Half an hour before midnight in UTC is already the next day in Zurich.
            var lateOnThursdayInUtc = new FakeLighthouseClock(new DateTimeOffset(2026, 10, 1, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));
            await GivenSignInAndAccessRulesAreOn(services => services.AddSingleton<ILighthouseClock>(lateOnThursdayInUtc));
            foreach (var (level, number) in new[] { (1, 7), (2, 7) })
            {
                var unit = await GivenAUnit(level, number, new ReportToStore(level, "Engagement start"));
                await GivenInesMayChange(unit);

                var first = await GivenANote(InesByName, unit, level, "  Team grew to 9  ");
                var second = await GivenANote(InesByName, unit, level, "Training took place");
                var listed = await NotesRead(InesByName, level, number, level);
                var edited = await WhenEditing(InesByName, level, number, level, first, "Team grew to 12");
                var deleted = await WhenDeleting(InesByName, level, number, level, second);
                var afterwards = await NotesRead(InesByName, level, number, level);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(listed, Is.EqualTo(new[] { Line(second, "Training took place", "Ines Moreau", null, true), Line(first, "Team grew to 9", "Ines Moreau", null, true) }), $"WHAT: the notes on level {level} differ. WHY: the report shows the newest first, signed, with the instance's day, and offers the author a change. HOW: answer Report.notes from the note queries with the signed caller.");
                    AssertSameContent(edited, """{"data":{"editReportNote":{"note":{"id":""" + first + ""","text":"Team grew to 12","createdOn":"2026-10-02","lastEditedOn":"2026-10-02","authorDisplayName":"Ines Moreau","canModify":true},"refusal":null}}}""", $"WHAT: the change on level {level} was answered {edited}. WHY: the screen shows the note it is answered with. HOW: answer the changed note.");
                    AssertSameContent(deleted, Deleted, $"WHAT: the delete on level {level} was answered {deleted}. WHY: no refusal means it is gone. HOW: answer a payload without a refusal.");
                    Assert.That(afterwards, Is.EqualTo(new[] { Line(first, "Team grew to 12", "Ines Moreau", "2026-10-02", true) }), $"WHAT: the stored notes on level {level} differ. WHY: the change and the delete must be stored. HOW: write through the note commands.");
                }
            }
        }

        [Test]
        public async Task Another_writer_is_offered_no_change_of_a_note_and_is_refused_one()
        {
            await GivenSignInAndAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7, new ReportToStore(1, "Engagement start"));
            await GivenInesMayChange(unit);
            var note = await GivenANote(InesByName, unit, 1, "Hers");

            var listed = await NotesRead(AlexByName, 1, 7, 1);
            var edit = await WhenEditing(AlexByName, 1, 7, 1, note, "His");
            var delete = await WhenDeleting(AlexByName, 1, 7, 1, note);
            var afterwards = await NotesRead(InesByName, 1, 7, 1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.EqualTo(new[] { Line(note, "Hers", "Ines Moreau", null, false) }), "WHAT: another writer's view of the note differs. WHY: nothing is offered that would be refused. HOW: judge canModify for whoever asks.");
                AssertSameContent(edit, Refused("editReportNote", "NOTE_NOT_YOURS"), $"WHAT: the change was answered {edit}. WHY: only the author changes a signed note. HOW: pass the asking person to the note commands.");
                AssertSameContent(delete, DeleteRefused("NOTE_NOT_YOURS"), $"WHAT: the delete was answered {delete}. WHY: only the author deletes a signed note. HOW: pass the asking person to the note commands.");
                Assert.That(afterwards, Is.EqualTo(new[] { Line(note, "Hers", "Ines Moreau", null, true) }), "WHAT: the note changed, or its author is no longer offered a change. WHY: a refusal changes nothing. HOW: write only through the note commands.");
            }
        }

        [Test]
        public async Task With_sign_in_off_a_note_carries_no_name_and_anybody_changes_and_removes_it()
        {
            await GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton(SignIn(AuthMode.Disabled));
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = false, GroupClaimName = "groups" }));
            });
            var unit = await GivenAUnit(2, 7, new ReportToStore(1, "Engagement start"));

            var note = await GivenANote(Nobody, unit, 1, "Unsigned");
            var listed = await NotesRead(Nobody, 2, 7, 1);
            var edit = await WhenEditing(Nobody, 2, 7, 1, note, "Still unsigned");
            var delete = await WhenDeleting(Nobody, 2, 7, 1, note);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.EqualTo(new[] { Line(note, "Unsigned", null, null, true) }), "WHAT: the note differs. WHY: without sign-in nobody is named and anybody may change it. HOW: ask as an anonymous caller when sign-in is off.");
                Assert.That(edit, Does.Contain("\"text\":\"Still unsigned\"").And.Contain("\"refusal\":null"), $"WHAT: the change was answered {edit}. WHY: an unsigned note is anybody's to change. HOW: pass the anonymous caller to the note commands.");
                AssertSameContent(delete, Deleted, $"WHAT: the delete was answered {delete}. WHY: an unsigned note is anybody's to delete. HOW: pass the anonymous caller to the note commands.");
                Assert.That(await NotesRead(Nobody, 2, 7, 1), Is.Empty, "WHAT: the note is still listed. WHY: it was deleted. HOW: delete through the note commands.");
            }
        }

        [Test]
        public async Task Somebody_signed_in_whom_nobody_can_name_writes_no_note_and_is_offered_no_change()
        {
            var signInMode = AuthMode.Disabled;
            var signIn = new Mock<IAuthModeResolver>();
            signIn.Setup(port => port.Resolve()).Returns(() => new RuntimeAuthStatus { Mode = signInMode });
            await GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton(signIn.Object);
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = false, GroupClaimName = "groups" }));
            });
            var unit = await GivenAUnit(1, 7, new ReportToStore(1, "Engagement start"));
            var note = await GivenANote(Nobody, unit, 1, "Unsigned");

            // Sign-in is switched on, and the identity provider gives this person no subject to keep a profile under.
            signInMode = AuthMode.Enabled;
            var withoutSubject = new ClaimsPrincipal(new ClaimsIdentity([new Claim("name", "Sam Doe")], "oidc"));
            var listed = await NotesRead(withoutSubject, 1, 7, 1);
            var add = await WhenAdding(withoutSubject, 1, 7, 1, "Mine");
            var edit = await WhenEditing(withoutSubject, 1, 7, 1, note, "Changed");
            var delete = await WhenDeleting(withoutSubject, 1, 7, 1, note);
            var afterwards = await NotesRead(withoutSubject, 1, 7, 1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.EqualTo(new[] { Line(note, "Unsigned", null, null, false) }), "WHAT: the view of somebody nobody can name differs. WHY: they may change no note. HOW: ask as an unresolved caller, never as an anonymous one.");
                AssertSameContent(add, Refused("addReportNote", "NOTE_AUTHOR_UNKNOWN"), $"WHAT: adding was answered {add}. WHY: a note cannot be signed for them. HOW: pass the unresolved caller to the note commands.");
                AssertSameContent(edit, Refused("editReportNote", "NOTE_AUTHOR_UNKNOWN"), $"WHAT: the change was answered {edit}. WHY: they may change no note, not even an unsigned one. HOW: pass the unresolved caller to the note commands.");
                AssertSameContent(delete, DeleteRefused("NOTE_AUTHOR_UNKNOWN"), $"WHAT: the delete was answered {delete}. WHY: they may delete no note, not even an unsigned one. HOW: pass the unresolved caller to the note commands.");
                Assert.That(afterwards, Is.EqualTo(listed), "WHAT: the stored notes changed. WHY: a refusal changes nothing. HOW: write only through the note commands.");
            }
        }

        [Test]
        public async Task The_notes_of_two_reports_asked_at_once_are_each_judged_for_the_person_asking()
        {
            await GivenSignInAndAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7, new ReportToStore(1, "First"), new ReportToStore(2, "Second"));
            await GivenInesMayChange(unit);
            await GivenANote(InesByName, unit, 1, "Hers");
            await GivenANote(AlexByName, unit, 2, "His");

            var answer = await WhenAsked(InesByName, NotesOfTwoReports, Unit(1, 7));

            AssertSameContent(answer, """{"data":{"unit":{"first":{"report":{"notes":[{"text":"Hers","canModify":true}]}},"second":{"report":{"notes":[{"text":"His","canModify":false}]}}}}}""", $"WHAT: both reports at once were answered {answer}. WHY: one request may read several reports, and each note is judged for whoever asks. HOW: learn who asks without two reads sharing the database at the same moment.");
        }

        [TestCase(true, TestName = "Someone who may only read a unit reads its notes and writes none")]
        [TestCase(false, TestName = "Someone who may not read a unit writes no note on it")]
        public async Task Without_the_right_to_change_no_note_is_added_changed_or_removed(bool mayRead)
        {
            await GivenSignInAndAccessRulesAreOn();
            foreach (var (level, number) in new[] { (1, 7), (2, 7) })
            {
                var unit = await GivenAUnit(level, number, new ReportToStore(level, "Engagement start"));
                var note = await GivenANote(AlexByName, unit, level, "Keep me");
                if (mayRead)
                {
                    await GivenInesMayRead(unit);
                }

                var add = await WhenAdding(InesByName, level, number, level, "Not allowed");
                var addToNothing = await WhenAdding(InesByName, level, number, ANumberNothingHas, "Not allowed");
                var addOnNothing = await WhenAdding(InesByName, level, ANumberNothingHas, level, "Not allowed");
                var edit = await WhenEditing(InesByName, level, number, level, note, "Changed");
                var editOfNothing = await WhenEditing(InesByName, level, number, level, ANumberNothingHas, "Changed");
                var delete = await WhenDeleting(InesByName, level, number, level, note);
                var deleteOfNothing = await WhenDeleting(InesByName, level, number, level, ANumberNothingHas);
                var stored = await NotesRead(AlexByName, level, number, level);

                using (Assert.EnterMultipleScope())
                {
                    foreach (var answer in new[] { add, edit, delete })
                    {
                        Assert.That(answer, Does.Contain("\"code\":\"not-allowed\""), $"WHAT: on level {level} the change was answered {answer}. WHY: writing a note needs the right to change the unit. HOW: check the write right of the level before the change runs.");
                    }

                    Assert.That(new[] { addToNothing, addOnNothing, editOfNothing, deleteOfNothing }, Is.EqualTo(new[] { add, add, edit, delete }), "WHAT: a missing unit, report or note is refused with another answer than a stored one. WHY: the difference tells what exists. HOW: refuse before looking anything up.");
                    Assert.That(stored, Is.EqualTo(new[] { Line(note, "Keep me", "Alex Chen", null, true) }), $"WHAT: the notes on level {level} changed. WHY: a refused change stores and removes nothing. HOW: check the right before writing.");
                    if (mayRead)
                    {
                        Assert.That(await NotesRead(InesByName, level, number, level), Is.EqualTo(new[] { Line(note, "Keep me", "Alex Chen", null, false) }), $"WHAT: a reader's view on level {level} differs. WHY: reading a unit includes the notes of its reports. HOW: answer Report.notes to whoever reached the report.");
                    }
                    else
                    {
                        var read = await WhenTheNotesAreAsked(InesByName, level, number, level);

                        Assert.That(read, Does.Contain("\"code\":\"not-allowed\""), $"WHAT: somebody who may not read level {level} was answered {read}. WHY: notes are read with their unit's right only. HOW: reach notes only through a checked report.");
                        Assert.That(await WhenTheNotesAreAsked(InesByName, level, number, ANumberNothingHas), Is.EqualTo(read), "WHAT: a missing report is answered differently from a stored one. WHY: the difference tells what exists. HOW: refuse before looking anything up.");
                    }
                }
            }
        }

        [Test]
        public async Task A_note_or_report_the_unit_does_not_hold_is_refused_as_not_found_and_a_missing_unit_is_an_error()
        {
            await GivenSignInAndAccessRulesAreOn();
            var own = await GivenAUnit(1, 7, new ReportToStore(1, "Own"), new ReportToStore(4, "Own, another"));
            var other = await GivenAUnit(1, 8, new ReportToStore(2, "Of another unit"));
            var sameNumber = await GivenAUnit(2, 7, new ReportToStore(3, "Of the same number on another level"));
            var ofAnotherReport = await GivenANote(AlexByName, own, 4, "On another report");
            var ofAnotherUnit = await GivenANote(AlexByName, other, 2, "On another unit");
            var ofAnotherLevel = await GivenANote(AlexByName, sameNumber, 3, "On another level");

            foreach (var (report, note) in new[] { (1, ofAnotherReport), (2, ofAnotherUnit), (3, ofAnotherLevel), (ANumberNothingHas, ofAnotherReport) })
            {
                var edit = await WhenEditing(AlexByName, 1, 7, report, note, "Taken over");
                var delete = await WhenDeleting(AlexByName, 1, 7, report, note);

                using (Assert.EnterMultipleScope())
                {
                    AssertSameContent(edit, Refused("editReportNote", "NOT_FOUND"), $"WHAT: changing note {note} through report {report} was answered {edit}. WHY: a note belongs to one report of one unit. HOW: find it by level, number, report and note together.");
                    AssertSameContent(delete, DeleteRefused("NOT_FOUND"), $"WHAT: deleting note {note} through report {report} was answered {delete}. WHY: a note belongs to one report of one unit. HOW: find it by level, number, report and note together.");
                }
            }

            foreach (var report in new[] { 2, 3, ANumberNothingHas })
            {
                var add = await WhenAdding(AlexByName, 1, 7, report, "Misplaced");

                AssertSameContent(add, Refused("addReportNote", "NOT_FOUND"), $"WHAT: adding to report {report} was answered {add}. WHY: the unit holds no such report. HOW: answer the refusal of the note commands.");
            }

            var onNothing = new[]
            {
                await WhenAdding(AlexByName, 1, ANumberNothingHas, 1, "Nowhere"),
                await WhenEditing(AlexByName, 2, ANumberNothingHas, 3, ofAnotherLevel, "Nowhere"),
                await WhenDeleting(AlexByName, 1, ANumberNothingHas, 1, ofAnotherReport),
            };

            using (Assert.EnterMultipleScope())
            {
                foreach (var answer in onNothing)
                {
                    Assert.That(answer, Does.Contain("\"code\":\"not-found\""), $"WHAT: a change on a unit that does not exist was answered {answer}. WHY: it is not a refusal about a note. HOW: answer the error not-found.");
                }

                Assert.That(await NotesRead(AlexByName, 1, 8, 2), Is.EqualTo(new[] { Line(ofAnotherUnit, "On another unit", "Alex Chen", null, true) }), "WHAT: another unit's notes changed. WHY: a refusal changes nothing. HOW: write only through the note commands.");
                Assert.That(await NotesRead(AlexByName, 2, 7, 3), Is.EqualTo(new[] { Line(ofAnotherLevel, "On another level", "Alex Chen", null, true) }), "WHAT: the notes of the same unit number on another level changed. WHY: a number belongs to its level. HOW: find by level and number together.");
                Assert.That(await NotesRead(AlexByName, 1, 7, 1), Is.Empty, "WHAT: a misplaced note landed on the unit's own report. WHY: a refusal stores nothing. HOW: add only through the note commands.");
                Assert.That(await NotesRead(AlexByName, 1, 7, 4), Is.EqualTo(new[] { Line(ofAnotherReport, "On another report", "Alex Chen", null, true) }), "WHAT: the other report's note changed. WHY: a refusal changes nothing. HOW: write only through the note commands.");
            }
        }

        [Test]
        public async Task A_text_that_is_refused_names_its_reason_and_keeps_the_stored_notes()
        {
            await GivenSignInAndAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7, new ReportToStore(1, "Engagement start"));
            var note = await GivenANote(AlexByName, unit, 1, "Keep me");

            var add = await WhenAdding(AlexByName, 1, 7, 1, "   ");
            var edit = await WhenEditing(AlexByName, 1, 7, 1, note, new string('n', 2001));

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(add, Refused("addReportNote", "NOTE_TEXT_MISSING"), $"WHAT: adding a blank note was answered {add}. WHY: the note area words the refusal by its reason. HOW: answer the refusal of the note commands.");
                AssertSameContent(edit, Refused("editReportNote", "NOTE_TEXT_TOO_LONG"), $"WHAT: a too long change was answered {edit}. WHY: the note area words the refusal by its reason. HOW: answer the refusal of the note commands.");
                Assert.That(await NotesRead(AlexByName, 1, 7, 1), Is.EqualTo(new[] { Line(note, "Keep me", "Alex Chen", null, true) }), "WHAT: the stored notes changed. WHY: a refusal changes nothing. HOW: write only through the note commands.");
            }
        }

        [Test]
        public async Task The_answers_about_notes_the_frontend_is_tested_with_are_the_answers_the_server_gives()
        {
            await GivenSignInAndAccessRulesAreOn();
            await GivenAUnit(3, 12, new ReportToStore(4, "Engagement start"));
            var sample = JsonNode.Parse(TheSample("report-notes-answers.json"))!;

            var added = await WhenAdding(AlexByName, 3, 12, 4, "Team grew to 9");
            var refused = await WhenAdding(AlexByName, 3, 12, 4, " ");
            var changed = await WhenEditing(AlexByName, 3, 12, 4, 1, "Team grew to 12");
            var read = await WhenTheNotesAreAsked(AlexByName, 3, 12, 4);
            var deleted = await WhenDeleting(AlexByName, 3, 12, 4, 1);
            var gone = await WhenTheNotesAreAsked(AlexByName, 3, 12, ANumberNothingHas);

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, answer) in new[] { ("added", added), ("refused", refused), ("changed", changed), ("read", read), ("deleted", deleted), ("gone", gone) })
                {
                    AssertSameContent(answer, sample[name]!.ToJsonString(), $"WHAT: the answer \"{name}\" was {answer}. WHY: the frontend's tests read the sample. HOW: give its content, or change it together with the frontend.");
                }
            }
        }

        private Task GivenSignInAndAccessRulesAreOn(Action<IServiceCollection>? standIns = null)
            => GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton(SignIn(AuthMode.Enabled));
                standIns?.Invoke(services);
            });

        private static IAuthModeResolver SignIn(AuthMode mode)
        {
            var signIn = new Mock<IAuthModeResolver>();
            signIn.Setup(port => port.Resolve()).Returns(new RuntimeAuthStatus { Mode = mode });
            return signIn.Object;
        }

        private static ClaimsPrincipal Named(string subject, string name)
            => new(new ClaimsIdentity([new Claim("sub", subject), new Claim("name", name)], "oidc"));

        private async Task<int> GivenANote(ClaimsPrincipal who, UnitId unit, int report, string text)
        {
            var answer = await WhenAdding(who, unit.Level.ToNumber(), unit.Number, report, text);
            var id = JsonNode.Parse(answer)?["data"]?["addReportNote"]?["note"]?["id"]?.GetValue<int>();
            Assert.That(id, Is.Not.Null, $"WHAT: adding the note \"{text}\" was answered {answer}. WHY: the report must hold it afterwards. HOW: add through the note commands and answer the note.");
            return id!.Value;
        }

        private Task<string> WhenAdding(ClaimsPrincipal who, int level, int number, int report, string text)
            => WhenAsked(who, AddOne, new Dictionary<string, object?> { ["unit"] = Unit(level, number), ["reportId"] = report, ["text"] = text });

        private Task<string> WhenEditing(ClaimsPrincipal who, int level, int number, int report, int note, string text)
            => WhenAsked(who, EditOne, new Dictionary<string, object?> { ["unit"] = Unit(level, number), ["reportId"] = report, ["noteId"] = note, ["text"] = text });

        private Task<string> WhenDeleting(ClaimsPrincipal who, int level, int number, int report, int note)
            => WhenAsked(who, DeleteOne, new Dictionary<string, object?> { ["unit"] = Unit(level, number), ["reportId"] = report, ["noteId"] = note });

        private Task<string> WhenTheNotesAreAsked(ClaimsPrincipal who, int level, int number, int report)
            => WhenAsked(who, NotesOfOneReport, new Dictionary<string, object?> { ["level"] = level, ["number"] = number, ["id"] = report });

        /// <summary>One line per note, in the order answered.</summary>
        private async Task<string[]> NotesRead(ClaimsPrincipal who, int level, int number, int report)
        {
            var answer = await WhenTheNotesAreAsked(who, level, number, report);
            var notes = JsonNode.Parse(answer)?["data"]?["unit"]?["report"]?["report"]?["notes"]?.AsArray();
            Assert.That(notes, Is.Not.Null, $"WHAT: the notes of report {report} were answered {answer}. WHY: a report comes with its notes. HOW: give Report a field notes.");
            return [.. notes!.Select(note => Line(
                note!["id"]!.GetValue<int>(),
                note["text"]!.GetValue<string>(),
                note["authorDisplayName"]?.GetValue<string>(),
                note["lastEditedOn"]?.GetValue<string>(),
                note["canModify"]!.GetValue<bool>(),
                note["createdOn"]!.GetValue<string>()))];
        }

        private static string Line(int id, string text, string? author, string? editedOn, bool canModify, string createdOn = "2026-10-02")
            => $"{id} \"{text}\" by {author ?? "nobody"}, written {createdOn}, edited {editedOn ?? "never"}, {(canModify ? "changeable" : "read only")}";

        private static Dictionary<string, object?> Unit(int level, int number) => new() { ["level"] = level, ["number"] = number };

        private static string Refused(string mutation, string reason)
            => new JsonObject { ["data"] = new JsonObject { [mutation] = new JsonObject { ["note"] = null, ["refusal"] = new JsonObject { ["reason"] = reason, ["earliestStart"] = null } } } }.ToJsonString();

        private static string DeleteRefused(string reason)
            => new JsonObject { ["data"] = new JsonObject { ["deleteReportNote"] = new JsonObject { ["refusal"] = new JsonObject { ["reason"] = reason, ["earliestStart"] = null } } } }.ToJsonString();

        private static void AssertSameContent(string answer, string expected, string message)
            => Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), JsonNode.Parse(expected)), Is.True, message);
    }
}
