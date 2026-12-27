using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// Whether a report's notes are printed in its PDF, and with whose names, over the GraphQL schema: what a new report and
    /// one from before start with, how the choice is made for one unit and for several, and that an edit about something
    /// else leaves it alone.
    /// </summary>
    [TestFixture]
    public class ReportNotesInPdfOverGraphQlTest : ReportNotesInPdfAtThePortTest
    {
        private const string Notes =
            "query ReportNotes($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { notes { id text createdOn lastEditedOn authorDisplayName canModify } } refusal { reason earliestStart } } } }";

        private const string CreateSeveral =
            "mutation CreateReports($units: [UnitKey!]!, $report: NewReport!) { createReports(units: $units, report: $report) { outcomes { level number unitName reportId refusal { reason earliestStart } } refusal { reason earliestStart } } }";

        private static readonly (int Level, int Number)[] TwoUnits = [(1, 7), (3, 12)];

        private static readonly string[] NeverChosenThenChosenAndKeptThenOff = ["NONE", "NONE", "WITH_NAMES", "WITH_NAMES", "NONE"];

        [TestCase(false, null, "NONE", TestName = "A new report prints no notes until somebody asks for them")]
        [TestCase(false, "WITHOUT_NAMES", "WITHOUT_NAMES", TestName = "A report created to print its notes without names says so")]
        [TestCase(true, "WITH_NAMES", "WITH_NAMES", TestName = "Reports created for several units each print their notes as chosen once")]
        public async Task A_new_report_says_whether_its_notes_are_printed(bool forSeveral, string? chosen, string expected)
        {
            await GivenTheUnits();
            var report = ANewReport(chosen);

            var units = forSeveral ? TwoUnits : [(1, 7)];
            var created = forSeveral
                ? await WhenAsked(Alex, CreateSeveral, new Dictionary<string, object?> { ["units"] = units.Select(unit => Unit(unit.Level, unit.Number)).ToList(), ["report"] = report })
                : await WhenOneIsCreated(report);
            var answers = new List<string>();
            foreach (var (level, number) in units)
            {
                answers.Add(await WhenItIsRead(level, number, await TheOnlyReportOf(level, number, created)));
            }

            Assert.That(answers.Select(NotesChoiceIn), Is.All.EqualTo(expected), $"WHAT: the reports read as {string.Join(" and ", answers.Select(NotesChoiceIn))}. WHY: notes are printed only where somebody asked for them, and every unit gets the one choice. HOW: hand the choice to each creation, and answer NONE where none was made.");
        }

        [Test]
        public async Task A_report_from_before_prints_no_notes_until_chosen_and_an_edit_about_something_else_keeps_the_choice()
        {
            await GivenTheUnits(AReportFromBefore());

            var opened = await WhenItIsRead(1, 7, 1);
            var renamedBefore = await WhenItIsEdited(1, AnEdit(StoredToken));
            var chosen = await WhenItIsEdited(1, AnEdit(TokenIn(renamedBefore), "WITH_NAMES"));
            var renamedAfter = await WhenItIsEdited(1, AnEdit(TokenIn(chosen)));
            var switchedOff = await WhenItIsEdited(1, AnEdit(TokenIn(renamedAfter), "NONE"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { opened, renamedBefore, chosen, renamedAfter, switchedOff }.Select(NotesChoiceIn), Is.EqualTo(NeverChosenThenChosenAndKeptThenOff), "WHAT: opened, renamed, chosen, renamed and switched off, the report reads otherwise. WHY: only somebody who names the notes changes whether they are printed. HOW: change the choice when an edit names it, and leave it as stored when it does not.");
                Assert.That(SectionsIn(chosen), Is.EqualTo(SectionsIn(opened)), $"WHAT: asking for the notes left the sections {SectionsIn(chosen)}. WHY: whether notes are printed says nothing about the numbers a report shows. HOW: leave the sections alone when an edit names none.");
            }
        }

        [Test]
        public async Task The_answers_the_frontend_is_tested_with_are_the_answers_the_server_gives()
        {
            await GivenTheUnits(TheReportOfTheSample(4, "Notes with names"), TheReportOfTheSample(5, "Notes without names"), TheReportOfTheSample(6, "Notes not printed"));
            await GivenTheStoredNotesChoice(4, "\"with-names\"");
            await GivenTheStoredNotesChoice(5, "\"without-names\"");
            await GivenTheNotesOfTheSample(4);
            var sample = JsonNode.Parse(TheSample("report-notes-in-pdf-answers.json"))!;

            (string Name, string Answer)[] answers =
            [
                ("withNames", await WhenItIsRead(1, 7, 4)),
                ("withoutNames", await WhenItIsRead(1, 7, 5)),
                ("notPrinted", await WhenItIsRead(1, 7, 6)),
                ("notes", await WhenAsked(Alex, Notes, TheReport(1, 7, 4))),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, answer) in answers)
                {
                    Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), sample[name]), Is.True, $"WHAT: the answer '{name}' was {answer}. WHY: the frontend's tests read the sample, and prove nothing about an answer the server does not give. HOW: answer each report with its choice for the notes, NONE where the row holds none.");
                }
            }
        }

        private static ReportToStore TheReportOfTheSample(int id, string name) => AReportFromBefore() with { Id = id, Name = name };

        /// <summary>The newest note was edited and signed; nobody known signed the older one.</summary>
        private Task<int> GivenTheNotesOfTheSample(int reportId) => InTheDatabase(async context =>
        {
            context.ReportNotes.AddRange(
                new ReportNote { Id = 1, ReportId = reportId, Text = "Two people joined in October,\nso WIP went up on purpose.", CreatedAt = At(20), LastEditedAt = At(21), AuthorDisplayName = "Ann Example" },
                new ReportNote { Id = 2, ReportId = reportId, Text = "We changed how we size Work Items.", CreatedAt = At(2) });
            return await context.SaveChangesAsync();
        });

        private static DateTime At(int dayOfDecember) => new(2026, 12, dayOfDecember, 10, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>What the scenarios about printing a report's notes share: the units, what a caller sends, and the row it leaves.</summary>
    public abstract class ReportNotesInPdfAtThePortTest : GraphQlAtThePortTest
    {
        protected const string StoredToken = "11111111-1111-1111-1111-111111111111";

        private const string Content =
            "id name templateKey createdOn concurrencyToken shownMetricKeys notesInPdf sections { id metricSettings { numbers } } thenAndNow { thenWindow { start end lengthDays } nowWindow { start end lengthDays } thenRebuildable metrics { key atThen { number value sampleSize absentReason } atNow { number value sampleSize absentReason } } }";

        private const string ReadOne =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { " + Content + " } refusal { reason earliestStart } } } }";

        private const string CreateOne =
            "mutation CreateReport($unit: UnitKey!, $report: NewReport!) { createReport(unit: $unit, report: $report) { report { id } refusal { reason earliestStart } } }";

        private const string EditOne =
            "mutation EditReport($unit: UnitKey!, $id: Int!, $edit: ReportEdit!) { editReport(unit: $unit, id: $id, edit: $edit) { report { " + Content + " } refusal { reason earliestStart } } }";

        private const string NotesMember = "notesInPdf";

        private static readonly string[] Wip = ["wip"];

        // What the schema's container was built from, kept so a scenario can reach the rows of its own database.
        private IServiceCollection? registered;

        // --- Given ---

        /// <summary>Checkout 1-7, which holds the reports named, and Checkout 3-12, which holds none.</summary>
        protected async Task GivenTheUnits(params ReportToStore[] reports)
        {
            // Whether a reader may change a note depends on whether sign-in is on, so reading notes asks for that.
            var signIn = new Mock<IAuthModeResolver>();
            signIn.Setup(port => port.Resolve()).Returns(new RuntimeAuthStatus { Mode = AuthMode.Enabled });
            await GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton(signIn.Object);
                registered = services;
            });
            await GivenAUnit(1, 7, reports);
            await GivenAUnit(3, 12);
        }

        /// <summary>A report that shows WIP and whose row says nothing about its sections or its notes.</summary>
        protected static ReportToStore AReportFromBefore() => new(1, "Keep me")
        {
            ConcurrencyToken = Guid.Parse(StoredToken),
            ShownMetricKeys = Wip,
            Captures = new Dictionary<string, JsonObject>
            {
                ["wip"] = JsonNode.Parse("""{"average":{"value":2.4,"sampleSize":30},"median":{"value":4,"sampleSize":30},"min":{"value":1,"sampleSize":30},"max":{"value":6,"sampleSize":30}}""")!.AsObject(),
            },
        };

        /// <summary>The notes choice as this or another version of Lighthouse left it on the row.</summary>
        protected async Task GivenTheStoredNotesChoice(int reportId, string value)
        {
            var payload = await TheStoredPayload(reportId);
            payload[NotesMember] = JsonNode.Parse(value);
            var json = payload.ToJsonString();
            await InTheDatabase(context => context.Database.ExecuteSqlAsync($"UPDATE \"Reports\" SET \"TemplatePayloadJson\" = {json} WHERE \"Id\" = {reportId}"));
        }

        // --- What a caller sends; a notes choice left out is not named ---

        protected static Dictionary<string, object?> Unit(int level, int number) => new() { ["level"] = level, ["number"] = number };

        protected static Dictionary<string, object?> TheReport(int level, int number, int id) => new(Unit(level, number)) { ["id"] = id };

        protected static Dictionary<string, object?> ANewReport(string? notesInPdf = null) => Naming(notesInPdf, new()
        {
            ["templateKey"] = "then-and-now",
            ["name"] = "Engagement start",
            ["shownMetricKeys"] = Wip,
            ["thenAndNow"] = new Dictionary<string, object?> { ["thenEndDate"] = "2026-07-31", ["thenLengthDays"] = 30 },
        });

        protected static Dictionary<string, object?> AnEdit(string token, string? notesInPdf = null) => Naming(notesInPdf, new()
        {
            ["name"] = "Renamed",
            ["shownMetricKeys"] = Wip,
            ["concurrencyToken"] = token,
        });

        private static Dictionary<string, object?> Naming(string? notesInPdf, Dictionary<string, object?> request)
        {
            if (notesInPdf is not null)
            {
                request[NotesMember] = notesInPdf;
            }

            return request;
        }

        // --- When ---

        protected Task<string> WhenOneIsCreated(Dictionary<string, object?> report)
            => WhenAsked(Alex, CreateOne, new Dictionary<string, object?> { ["unit"] = Unit(1, 7), ["report"] = report });

        protected Task<string> WhenItIsRead(int level, int number, int id) => WhenAsked(Alex, ReadOne, TheReport(level, number, id));

        protected Task<string> WhenItIsEdited(int id, Dictionary<string, object?> edit)
            => WhenAsked(Alex, EditOne, new Dictionary<string, object?> { ["unit"] = Unit(1, 7), ["id"] = id, ["edit"] = edit });

        // --- Reading the answers and the row ---

        /// <summary>The choice answered, or the whole answer when it holds none, so a failure shows why.</summary>
        protected static string NotesChoiceIn(string answer) => ReportIn(answer)?[NotesMember]?.GetValue<string>() ?? answer;

        protected static string SectionsIn(string answer) => ReportIn(answer)?["sections"]?.ToJsonString() ?? answer;

        protected static string TokenIn(string answer) => ReportIn(answer)?["concurrencyToken"]?.GetValue<string>() ?? Guid.Empty.ToString();

        protected async Task<int> TheOnlyReportOf(int level, int number, string created)
        {
            var listed = JsonNode.Parse(await WhenTheReportsAreAsked(Alex, level, number))!["data"]!["unit"]!["reports"]!["reports"]!.AsArray();
            Assert.That(listed, Has.Count.EqualTo(1), $"WHAT: the creation was answered {created}, and level {level} number {number} holds {listed.Count} reports. WHY: the choice is allowed, so the unit gets its report. HOW: take the notes choice with a new report.");
            return listed[0]!["id"]!.GetValue<int>();
        }

        /// <summary>The notes choice the row holds, as JSON, or that it holds none.</summary>
        protected async Task<string> TheStoredNotesChoice(int reportId)
            => (await TheStoredPayload(reportId))[NotesMember]?.ToJsonString() ?? "nothing";

        protected async Task<T> InTheDatabase<T>(Func<LighthouseAppContext, Task<T>> step)
        {
            await using var provider = registered!.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            return await step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private Task<JsonObject> TheStoredPayload(int reportId)
            => InTheDatabase(async context => JsonNode.Parse((await context.Reports.AsNoTracking().SingleAsync(report => report.Id == reportId)).TemplatePayloadJson)!.AsObject());

        private static JsonNode? ReportIn(string answer)
        {
            var data = JsonNode.Parse(answer)?["data"];
            return data?["editReport"]?["report"] ?? data?["unit"]?["report"]?["report"];
        }
    }
}
