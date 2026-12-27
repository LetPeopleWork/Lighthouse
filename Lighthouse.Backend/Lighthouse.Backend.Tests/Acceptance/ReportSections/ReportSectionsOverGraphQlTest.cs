using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// The sections of a report over the GraphQL schema: which numbers a new report starts with, which ones its creator
    /// chooses, for one unit and for several, how a report from before or from a later version reads, and what a choice is
    /// refused for. A section is written here as its id with its shown numbers, "wip[median max]", in the order answered;
    /// a section without a choice of numbers is its id alone.
    /// </summary>
    [TestFixture]
    public class ReportSectionsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string Content =
            "id name templateKey createdOn concurrencyToken shownMetricKeys sections { id metricSettings { numbers } } thenAndNow { thenWindow { start end lengthDays } nowWindow { start end lengthDays } thenRebuildable metrics { key atThen { number value sampleSize absentReason } atNow { number value sampleSize absentReason } } }";

        private const string ReadOne =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { " + Content + " } refusal { reason earliestStart } } } }";

        private const string Templates =
            "query ReportTemplates($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportTemplates { today earliestStart minimumLengthDays templates { templateKey metrics { key numbers startingNumbers } } } } }";

        private const string Options =
            "query ReportCreationOptions { reportCreationOptions { today minimumLengthDays templates { templateKey metricKeys { leaf upper } metrics { key numbers startingNumbers } } units { level number name earliestStart } } }";

        private const string CreateOne =
            "mutation CreateReport($unit: UnitKey!, $report: NewReport!) { createReport(unit: $unit, report: $report) { report { id } refusal { reason earliestStart } } }";

        private const string CreateSeveral =
            "mutation CreateReports($units: [UnitKey!]!, $report: NewReport!) { createReports(units: $units, report: $report) { outcomes { level number unitName reportId refusal { reason earliestStart } } refusal { reason earliestStart } } }";

        private const string EditOne =
            "mutation EditReport($unit: UnitKey!, $id: Int!, $edit: ReportEdit!) { editReport(unit: $unit, id: $id, edit: $edit) { report { " + Content + " } refusal { reason earliestStart } } }";

        private const string EveryNumber =
            "cycle-time[p95 p85 p70 p50], throughput[total perDay], wip[average median min max], work-item-age[average median min max], arrivals[total perDay]";

        private const string StartingNumbers =
            "cycle-time[p85 p50], throughput[total perDay], wip[median max], work-item-age[median max], arrivals[total perDay]";

        private const string StoredToken = "11111111-1111-1111-1111-111111111111";

        private const string LaterSection = """{ "id": "chart-1", "kind": "chart", "settings": { "chart": "cycle-time-scatterplot" } }""";

        private const string WipOfALaterVersion = """{ "id": "wip", "kind": "metric", "settings": { "numbers": ["average", "p99"] } }""";

        private const string CycleTimeOfALaterVersion = """{ "id": "cycle-time", "kind": "metric", "settings": { "numbers": ["p85", "p99"], "showTrend": true } }""";

        private static readonly string[] Wip = ["wip"];

        private static readonly string[] CycleTime = ["cycle-time"];

        private static readonly string[] WipAndCycleTime = ["wip", "cycle-time"];

        private static readonly string[] NothingShown = [];

        private static readonly string[] TheChosenNumberAndTheUnknownOne = ["p50", "p99"];

        private static readonly char[] Brackets = ['[', ']'];

        private static readonly (int Level, int Number)[] TwoUnits = [(1, 7), (3, 12)];

        // What the schema's container was built from, kept so a scenario can reach the rows of its own database.
        private IServiceCollection? registered;

        [TestCase(false, false, TestName = "A report created without a choice starts with two numbers per metric")]
        [TestCase(true, false, TestName = "Reports created for several units without a choice each start with two numbers per metric")]
        [TestCase(false, true, TestName = "A report shows the numbers chosen when it was created")]
        [TestCase(true, true, TestName = "Reports created for several units each show the numbers chosen once")]
        public async Task A_new_report_says_which_numbers_it_shows(bool forSeveral, bool chosen)
        {
            await GivenTheUnits();
            var report = ANewReport();
            if (chosen)
            {
                // Throughput names no numbers, so it starts as offered. Work Item Age is hidden, so it may name none.
                report["shownMetricKeys"] = WipAndCycleTime;
                report["sections"] = Sections(ASection("wip", "max", "average", "max"), ASection("cycle-time", "p95"), ASection("throughput"), ASection("work-item-age", []), ASection("arrivals", "perDay"));
            }

            var units = forSeveral ? TwoUnits : [(1, 7)];
            var created = forSeveral
                ? await WhenAsked(Alex, CreateSeveral, new Dictionary<string, object?> { ["units"] = units.Select(unit => Unit(unit.Level, unit.Number)).ToList(), ["report"] = report })
                : await WhenAsked(Alex, CreateOne, new Dictionary<string, object?> { ["unit"] = Unit(1, 7), ["report"] = report });
            var answers = new List<string>();
            foreach (var (level, number) in units)
            {
                answers.Add(await WhenItIsRead(level, number, await TheOnlyReportOf(level, number, created)));
            }

            var expected = chosen
                ? "wip[average max], cycle-time[p95], throughput[total perDay], work-item-age[average median min max], arrivals[perDay]"
                : StartingNumbers;
            Assert.That(answers.Select(SectionsIn), Is.All.EqualTo(expected), $"WHAT: the creation was answered {created} and the reports read as {string.Join(" and ", answers.Select(SectionsIn))}. WHY: every unit gets the one choice, and what is not chosen starts with two numbers. HOW: hand the asked sections to each creation, in the order asked, their numbers in the metric's own order and each once.");
        }

        [Test]
        public async Task A_number_hidden_with_its_metric_comes_back_when_the_metric_is_shown_again()
        {
            await GivenTheUnits();
            var report = ANewReport();
            report["shownMetricKeys"] = WipAndCycleTime;
            report["sections"] = Sections(ASection("wip", "average"), ASection("cycle-time", "p95"));
            var created = await WhenAsked(Alex, CreateOne, new Dictionary<string, object?> { ["unit"] = Unit(1, 7), ["report"] = report });
            var id = await TheOnlyReportOf(1, 7, created);
            var before = await WhenItIsRead(1, 7, id);

            var hidden = await WhenItIsEdited(id, AnEdit(CycleTime, TokenIn(before)));
            var shownAgain = await WhenItIsEdited(id, AnEdit(WipAndCycleTime, TokenIn(hidden)));
            var everyNumber = AnEdit(WipAndCycleTime, TokenIn(shownAgain));
            everyNumber["sections"] = Sections(ASection("wip", "average", "median", "min", "max"));
            var allShown = await WhenItIsEdited(id, everyNumber);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { hidden, shownAgain }.Select(SectionsIn), Is.All.EqualTo("wip[average], cycle-time[p95], throughput[total perDay], work-item-age[median max], arrivals[total perDay]"), $"WHAT: hiding WIP was answered {SectionsIn(hidden)}, showing it again {SectionsIn(shownAgain)}. WHY: hiding a metric does not forget which of its numbers were chosen. HOW: leave the sections alone when an edit names none.");
                Assert.That(SectionsIn(allShown), Does.StartWith("wip[average median min max], cycle-time[p95]"), $"WHAT: showing every number of WIP was answered {SectionsIn(allShown)}. WHY: an edit changes only the sections it names. HOW: put the named sections first, then the others as stored.");
                Assert.That(ThenOf(allShown, "wip"), Is.EqualTo(ThenOf(before, "wip")).And.Contain("median"), "WHAT: the Then values of WIP are not the ones the report was created with. WHY: hiding a number deletes nothing. HOW: change the choice only, never what Then captured.");
            }
        }

        [Test]
        public async Task A_report_from_before_shows_every_number_in_the_usual_order_also_after_it_is_renamed()
        {
            await GivenTheUnits(AReportFromBefore());
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(1), 7));

            var opened = await WhenItIsRead(1, 7, 1, Ines);
            var renamed = await WhenItIsEdited(1, AnEdit(WipAndCycleTime, StoredToken));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(SectionsIn(opened), Is.EqualTo(EveryNumber), $"WHAT: the report opens for somebody who may only read it as {SectionsIn(opened)}. WHY: a report from before looks as it did, whatever order its metrics were ticked in. HOW: read a report without sections as every number in the order of the metrics.");
                Assert.That(SectionsIn(renamed), Is.EqualTo(EveryNumber), $"WHAT: after renaming it shows {SectionsIn(renamed)}. WHY: a new name changes no number. HOW: read the sections, never fill them in with the starting numbers on an edit.");
            }
        }

        [TestCase("wip", "wip[]", "NO_NUMBER_SHOWN", TestName = "A shown metric without a number is refused")]
        [TestCase("wip", "wip[median p85]", "UNKNOWN_NUMBER", TestName = "A number the metric does not have is refused")]
        [TestCase("wip", "arrivals[p85]", "UNKNOWN_NUMBER", TestName = "A number Arrivals does not have is refused")]
        [TestCase("arrivals", "arrivals[]", "NO_NUMBER_SHOWN", TestName = "Arrivals shown without a number is refused")]
        [TestCase("wip", "wip[median],signals", "UNKNOWN_SECTION", TestName = "A section this version does not know is refused")]
        [TestCase("wip", "wip[median],wip[max]", "DUPLICATE_SECTION", TestName = "A section named twice is refused")]
        [TestCase("", "wip[median],wip[max]", "NO_METRIC_SHOWN", TestName = "A choice that shows no metric is refused as such before its sections are judged")]
        public async Task A_choice_that_cannot_be_shown_is_refused_with_its_reason_and_changes_nothing(string shown, string asked, string reason)
        {
            await GivenTheUnits(AReportFromBefore());
            var before = await TheStoredRow(1);
            var report = ANewReport();
            var edit = AnEdit(Wip, StoredToken);
            foreach (var request in new[] { report, edit })
            {
                request["shownMetricKeys"] = shown.Length == 0 ? NothingShown : new[] { shown };
                request["sections"] = SectionsWritten(asked);
            }

            var created = await WhenAsked(Alex, CreateOne, new Dictionary<string, object?> { ["unit"] = Unit(3, 12), ["report"] = report });
            var createdForSeveral = await WhenAsked(Alex, CreateSeveral, new Dictionary<string, object?> { ["units"] = TwoUnits.Select(unit => Unit(unit.Level, unit.Number)).ToList(), ["report"] = report });
            var edited = await WhenItIsEdited(1, edit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReasonsIn(created), Is.EqualTo(reason), $"WHAT: the creation was answered {created}. WHY: the wizard words the refusal by its reason. HOW: check the asked sections before anything is captured, after the shown metrics.");
                Assert.That(ReasonsIn(createdForSeveral), Is.EqualTo($"{reason}, {reason}"), $"WHAT: the run was answered {createdForSeveral}. WHY: each unit is refused for the one choice. HOW: hand the choice to every creation of the run.");
                Assert.That(ReasonsIn(edited), Is.EqualTo(reason), $"WHAT: the edit was answered {edited}. WHY: an edit is held to the same rules. HOW: check the asked sections before the row changes.");
                Assert.That((await StoredIds(), await TheStoredRow(1)), Is.EqualTo(("1", before)), "WHAT: a refused choice was stored. WHY: a refusal changes nothing. HOW: refuse before writing.");
            }
        }

        [Test]
        public async Task Numbers_chosen_on_an_outdated_report_are_refused_and_the_other_persons_choice_stays()
        {
            await GivenTheUnits(AReportFromBefore());
            var theirs = AnEdit(WipAndCycleTime, StoredToken);
            theirs["sections"] = Sections(ASection("cycle-time", "p95"));
            var mine = AnEdit(WipAndCycleTime, StoredToken);
            mine["sections"] = Sections(ASection("cycle-time", "p50"));

            _ = await WhenItIsEdited(1, theirs);
            var refused = await WhenItIsEdited(1, mine);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReasonsIn(refused), Is.EqualTo("CHANGED_MEANWHILE"), $"WHAT: the outdated edit was answered {refused}. WHY: somebody else changed the numbers since it was opened. HOW: check the token of the report for its sections too.");
                Assert.That(SectionsIn(await WhenItIsRead(1, 7, 1)), Does.StartWith("cycle-time[p95], throughput"), "WHAT: the other person's numbers are gone. WHY: a refused save loses nothing of theirs. HOW: store nothing on a refusal.");
            }
        }

        [Test]
        public async Task A_report_a_later_version_saved_opens_without_what_is_unknown_and_an_edit_of_its_sections_keeps_that()
        {
            await GivenTheUnits(AReportFromBefore());
            await GivenTheStoredPayloadHolds(1, "sections", $"[{WipOfALaterVersion},{LaterSection},{CycleTimeOfALaterVersion}]");
            await GivenTheStoredPayloadHolds(1, "notesInPdf", "\"with-initials\"");

            var opened = await WhenItIsRead(1, 7, 1);
            var edit = AnEdit(WipAndCycleTime, StoredToken);
            edit["sections"] = Sections(ASection("wip", "average"), ASection("cycle-time", "p50"));
            var edited = await WhenItIsEdited(1, edit);
            var payload = await TheStoredPayload(1);
            var stored = payload["sections"]?.AsArray().ToDictionary(section => section!["id"]!.GetValue<string>(), section => section!) ?? [];
            var cycleTimeSettings = stored.GetValueOrDefault("cycle-time")?["settings"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(SectionsIn(opened), Is.EqualTo("wip[average], cycle-time[p85], throughput[total perDay], work-item-age[average median min max], arrivals[total perDay]"), $"WHAT: the report opens as {SectionsIn(opened)}. WHY: it opens without the sections and numbers this version does not know. HOW: answer the known sections in their stored order, then the missing ones with every number.");
                Assert.That(SectionsIn(edited), Does.StartWith("wip[average], cycle-time[p50], throughput"), $"WHAT: the edit was answered {edited}. WHY: the new choice is what the reader sees. HOW: answer the sections as saved.");
                Assert.That(JsonNode.DeepEquals(stored.GetValueOrDefault("chart-1"), JsonNode.Parse(LaterSection)), Is.True, $"WHAT: the row holds the sections {payload["sections"]?.ToJsonString()}. WHY: the later version's section was never shown to the caller, so leaving it out is no wish to remove it. HOW: keep every stored section the edit did not name.");
                Assert.That(JsonNode.DeepEquals(stored.GetValueOrDefault("wip"), JsonNode.Parse(WipOfALaterVersion)), Is.True, "WHAT: the entry of WIP changed. WHY: it was asked for with the numbers it already shows. HOW: keep an unchanged entry as it is stored.");
                Assert.That(cycleTimeSettings?["showTrend"]?.GetValue<bool>(), Is.True, "WHAT: a setting this version does not know is gone from Cycle Time. WHY: only its numbers were changed. HOW: change the numbers inside the stored entry.");
                Assert.That(cycleTimeSettings?["numbers"]?.AsArray().Select(number => number!.GetValue<string>()), Is.EquivalentTo(TheChosenNumberAndTheUnknownOne), "WHAT: Cycle Time stores other numbers than the chosen one and the unknown one. WHY: the caller cannot name a number it was never shown. HOW: keep the stored numbers this version does not know beside the ones asked for.");
                Assert.That(payload["notesInPdf"]?.ToJsonString(), Is.EqualTo("\"with-initials\""), "WHAT: the stored notes choice changed. WHY: the edit did not name it. HOW: leave it alone, whatever its value.");
            }
        }

        [TestCase("\"by-metric\"", "7", TestName = "A report whose sections are a text and whose notes choice is a number shows every number")]
        [TestCase("""{"cycle-time":{"numbers":["p85"]}}""", """{"names":true}""", TestName = "A report whose sections and notes choice are objects shows every number")]
        [TestCase("""[1,null,{"kind":"metric"},{"id":7,"kind":"metric"},{"id":"wip","settings":{"numbers":["max"]}}]""", "[]", TestName = "Entries without an id or a kind say nothing about any metric")]
        [TestCase("""[{"id":"cycle-time","kind":"metric","settings":"p85"}]""", "null", TestName = "Settings of another shape mean every number")]
        [TestCase("""[{"id":"cycle-time","kind":"metric","settings":{"numbers":{"p85":true}}}]""", "true", TestName = "Numbers of another shape mean every number")]
        [TestCase("""[{"id":"cycle-time","kind":"metric","settings":{"numbers":["p99",7]}}]""", "\"\"", TestName = "Only unknown numbers mean every number")]
        public async Task A_report_with_sections_of_another_shape_opens_with_every_number_and_keeps_them_when_renamed(string sections, string notesInPdf)
        {
            await GivenTheUnits(AReportFromBefore());
            await GivenTheStoredPayloadHolds(1, "sections", sections);
            await GivenTheStoredPayloadHolds(1, "notesInPdf", notesInPdf);

            var opened = await WhenItIsRead(1, 7, 1);
            var renamed = await WhenItIsEdited(1, AnEdit(WipAndCycleTime, StoredToken));
            var payload = await TheStoredPayload(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(SectionsIn(opened), Is.EqualTo(EveryNumber), $"WHAT: the report was answered {opened}. WHY: no stored shape may stop a report from opening. HOW: take from the stored sections only what is understood.");
                Assert.That(ReasonsIn(renamed), Is.EqualTo("none"), $"WHAT: renaming it was answered {renamed}. WHY: what a later version stored does not stop an edit. HOW: do not judge stored sections.");
                Assert.That(JsonNode.DeepEquals(payload["sections"], JsonNode.Parse(sections)) && JsonNode.DeepEquals(payload["notesInPdf"], JsonNode.Parse(notesInPdf)), Is.True, $"WHAT: the row holds {payload["sections"]?.ToJsonString()} and {payload["notesInPdf"]?.ToJsonString()}. WHY: the edit named neither. HOW: write a member only when the edit names it.");
            }
        }

        [Test]
        public async Task The_answers_the_frontend_is_tested_with_are_the_answers_the_server_gives()
        {
            await GivenTheUnits(TheReportOfTheSample(4, "Engagement start"), TheReportOfTheSample(5, "Made before the choice"));
            await GivenTheStoredPayloadHolds(4, "sections", """[{"id":"cycle-time","kind":"metric","settings":{"numbers":["p85","p50"]}},{"id":"throughput","kind":"metric","settings":{"numbers":["total"]}},{"id":"wip","kind":"metric","settings":{"numbers":["median","max"]}},{"id":"work-item-age","kind":"metric","settings":{"numbers":["median","max"]}},{"id":"arrivals","kind":"metric"}]""");
            await GivenTheUnitWorked();
            var sample = JsonNode.Parse(TheSample("report-sections-answers.json"))!;

            (string Name, string Answer)[] answers =
            [
                ("templates", await WhenAsked(Alex, Templates, Unit(1, 7))),
                ("options", await WhenAsked(Alex, Options)),
                ("report", await WhenItIsRead(1, 7, 4)),
                ("reportFromBefore", await WhenItIsRead(1, 7, 5)),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, answer) in answers)
                {
                    Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), sample[name]), Is.True, $"WHAT: the answer '{name}' was {answer}. WHY: the frontend's tests read the sample, and prove nothing about an answer the server does not give. HOW: give its content: the numbers each metric offers and starts with, and the sections of each report.");
                }
            }
        }

        // --- Given ---

        /// <summary>Checkout 1-7, which holds the reports named, and Checkout 3-12, which holds none.</summary>
        private async Task GivenTheUnits(params ReportToStore[] reports)
        {
            await GivenAccessRulesAreOn(services => registered = services);
            await GivenAUnit(1, 7, reports);
            await GivenAUnit(3, 12);
        }

        /// <summary>A report without sections that shows WIP and Cycle Time, ticked in that order; it captured both and Arrivals.</summary>
        private static ReportToStore AReportFromBefore() => new(1, "Keep me")
        {
            ConcurrencyToken = Guid.Parse(StoredToken),
            ShownMetricKeys = WipAndCycleTime,
            Captures = new Dictionary<string, JsonObject>
            {
                ["wip"] = Captured("average", 7),
                ["cycle-time"] = Captured("p85", 21),
                ["arrivals"] = Captured("total", 3),
            },
        };

        private static ReportToStore TheReportOfTheSample(int id, string name) => new(id, name)
        {
            ConcurrencyToken = Guid.Parse(StoredToken),
            ShownMetricKeys = ["cycle-time", "throughput", "wip", "arrivals"],
            Captures = new Dictionary<string, JsonObject>
            {
                ["cycle-time"] = Frozen("""{"p95":{"value":10,"sampleSize":6},"p85":{"value":9,"sampleSize":6},"p70":{"value":5,"sampleSize":6},"p50":{"value":4,"sampleSize":6}}"""),
                ["throughput"] = Frozen("""{"total":{"value":6,"sampleSize":30},"perDay":{"value":0.2,"sampleSize":30}}"""),
                ["wip"] = Frozen("""{"average":{"value":2.4,"sampleSize":30},"median":{"value":4,"sampleSize":30},"min":{"value":1,"sampleSize":30},"max":{"value":6,"sampleSize":30}}"""),
                ["work-item-age"] = Frozen("""{"average":{"value":20.5,"sampleSize":30},"median":{"value":20,"sampleSize":30},"min":{"value":2,"sampleSize":30},"max":{"value":41,"sampleSize":30}}"""),
                ["arrivals"] = Frozen("""{"total":{"value":3,"sampleSize":30},"perDay":{"value":0.1,"sampleSize":30},"throughputPerDay":{"value":0.2,"sampleSize":30},"gapPerDay":{"value":-0.1,"sampleSize":30}}"""),
            },
        };

        /// <summary>Checkout 1-7 has three Work Items in progress since 24 Aug and finished four on 20 Sep, after 2, 4, 6 and 12 days.</summary>
        private Task<int> GivenTheUnitWorked() => InTheDatabase(async context =>
        {
            var unit = await context.Teams.SingleAsync(candidate => candidate.Id == 7);
            var finishedOn = new DateOnly(2026, 9, 20);
            WorkItem Finished(int days) => AWorkItemOf(unit, $"DONE-{days}", finishedOn.AddDays(1 - days), finishedOn);
            WorkItem InProgress(int number) => AWorkItemOf(unit, $"DOING-{number}", new DateOnly(2026, 8, 24), null);

            context.WorkItems.AddRange(Finished(2), Finished(4), Finished(6), Finished(12), InProgress(1), InProgress(2), InProgress(3));
            return await context.SaveChangesAsync();
        });

        private static WorkItem AWorkItemOf(Team unit, string referenceId, DateOnly startedOn, DateOnly? finishedOn) => new()
        {
            Team = unit,
            TeamId = unit.Id,
            ReferenceId = referenceId,
            Name = referenceId,
            Type = "User Story",
            State = finishedOn is null ? "In Progress" : "Done",
            StateCategory = finishedOn is null ? StateCategories.Doing : StateCategories.Done,
            CreatedDate = During(startedOn.AddDays(-1)),
            StartedDate = During(startedOn),
            ClosedDate = finishedOn is { } day ? During(day) : null,
            Order = "1",
        };

        private static DateTime During(DateOnly day) => day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);

        /// <summary>One member of the stored payload as another version of Lighthouse left it.</summary>
        private async Task GivenTheStoredPayloadHolds(int reportId, string member, string value)
        {
            var payload = await TheStoredPayload(reportId);
            payload[member] = JsonNode.Parse(value);
            var json = payload.ToJsonString();
            await InTheDatabase(context => context.Database.ExecuteSqlAsync($"UPDATE \"Reports\" SET \"TemplatePayloadJson\" = {json} WHERE \"Id\" = {reportId}"));
        }

        private static JsonObject Captured(string number, int value) => Frozen($$$"""{"{{{number}}}":{"value":{{{value}}},"sampleSize":30}}""");

        private static JsonObject Frozen(string values) => JsonNode.Parse(values)!.AsObject();

        // --- What a caller sends ---

        private static Dictionary<string, object?> Unit(int level, int number) => new() { ["level"] = level, ["number"] = number };

        private static Dictionary<string, object?> ANewReport() => new()
        {
            ["templateKey"] = "then-and-now",
            ["name"] = "Engagement start",
            ["shownMetricKeys"] = Wip,
            ["thenAndNow"] = new Dictionary<string, object?> { ["thenEndDate"] = "2026-07-31", ["thenLengthDays"] = 30 },
        };

        private static Dictionary<string, object?> AnEdit(string[] shownMetricKeys, string token) => new()
        {
            ["name"] = "Renamed",
            ["shownMetricKeys"] = shownMetricKeys,
            ["concurrencyToken"] = token,
        };

        private static List<Dictionary<string, object?>> Sections(params Dictionary<string, object?>[] sections) => [.. sections];

        private static Dictionary<string, object?> ASection(string id) => new() { ["id"] = id };

        private static Dictionary<string, object?> ASection(string id, params string[] numbers) => new()
        {
            ["id"] = id,
            ["metricSettings"] = new Dictionary<string, object?> { ["numbers"] = numbers },
        };

        /// <summary>Sections as a table row writes them: "wip[median max],arrivals".</summary>
        private static List<Dictionary<string, object?>> SectionsWritten(string written)
            => [.. written.Split(',').Select(section => section.Split(Brackets) is [var id, var numbers, ..]
                ? ASection(id, numbers.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                : ASection(section))];

        // --- When ---

        private Task<string> WhenItIsRead(int level, int number, int id, ClaimsPrincipal? who = null)
            => WhenAsked(who ?? Alex, ReadOne, new Dictionary<string, object?> { ["level"] = level, ["number"] = number, ["id"] = id });

        private Task<string> WhenItIsEdited(int id, Dictionary<string, object?> edit)
            => WhenAsked(Alex, EditOne, new Dictionary<string, object?> { ["unit"] = Unit(1, 7), ["id"] = id, ["edit"] = edit });

        // --- Reading the answers ---

        private static JsonNode? DataOf(string answer) => JsonNode.Parse(answer)?["data"];

        private static JsonNode? ReportIn(string answer)
            => DataOf(answer)?["editReport"]?["report"] ?? DataOf(answer)?["unit"]?["report"]?["report"];

        /// <summary>The sections answered, or the whole answer when it holds none, so a failure shows why.</summary>
        private static string SectionsIn(string answer)
            => ReportIn(answer)?["sections"] is JsonArray sections
                ? string.Join(", ", sections.Select(section => section!["metricSettings"] is JsonObject settings
                    ? $"{section["id"]}[{string.Join(' ', settings["numbers"]!.AsArray().Select(number => number!.GetValue<string>()))}]"
                    : $"{section["id"]}"))
                : answer;

        private static string ThenOf(string answer, string metric)
            => ReportIn(answer)?["thenAndNow"]?["metrics"]?.AsArray().SingleOrDefault(candidate => candidate!["key"]!.GetValue<string>() == metric)?["atThen"]?.ToJsonString() ?? answer;

        private static string TokenIn(string answer)
            => ReportIn(answer)?["concurrencyToken"]?.GetValue<string>() ?? Guid.Empty.ToString();

        /// <summary>Why each creation or edit was refused, "none" where it was not, or the whole answer when it holds neither.</summary>
        private static string ReasonsIn(string answer)
        {
            var data = DataOf(answer);
            if (data?["createReports"]?["outcomes"] is JsonArray outcomes)
            {
                return string.Join(", ", outcomes.Select(outcome => ReasonOf(outcome!)));
            }

            return (data?["createReport"] ?? data?["editReport"]) is { } payload ? ReasonOf(payload) : answer;
        }

        private static string ReasonOf(JsonNode payload) => payload["refusal"]?["reason"]?.GetValue<string>() ?? "none";

        private async Task<int> TheOnlyReportOf(int level, int number, string created)
        {
            var listed = JsonNode.Parse(await WhenTheReportsAreAsked(Alex, level, number))!["data"]!["unit"]!["reports"]!["reports"]!.AsArray();
            Assert.That(listed, Has.Count.EqualTo(1), $"WHAT: the creation was answered {created}, and level {level} number {number} holds {listed.Count} reports. WHY: the choice is allowed, so the unit gets its report. HOW: take the sections with a new report.");
            return listed[0]!["id"]!.GetValue<int>();
        }

        // --- The rows of the scenario's own database ---

        private async Task<JsonObject> TheStoredPayload(int reportId)
            => await InTheDatabase(async context => JsonNode.Parse((await context.Reports.AsNoTracking().SingleAsync(report => report.Id == reportId)).TemplatePayloadJson)!.AsObject());

        private Task<string> TheStoredRow(int reportId)
            => InTheDatabase(async context =>
            {
                var report = await context.Reports.AsNoTracking().SingleAsync(candidate => candidate.Id == reportId);
                return JsonSerializer.Serialize(new { report.Name, report.ShownMetricKeysJson, report.TemplatePayloadJson, report.ConcurrencyToken });
            });

        private Task<string> StoredIds()
            => InTheDatabase(async context => string.Join(", ", await context.Reports.OrderBy(report => report.Id).Select(report => report.Id).ToListAsync()));

        private async Task<T> InTheDatabase<T>(Func<LighthouseAppContext, Task<T>> step)
        {
            await using var provider = registered!.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            return await step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }
}
