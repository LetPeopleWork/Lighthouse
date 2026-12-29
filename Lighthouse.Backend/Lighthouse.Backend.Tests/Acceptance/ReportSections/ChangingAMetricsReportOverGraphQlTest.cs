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
    /// Changing a report made of picked charts, over the GraphQL schema: its name, its days back and its sections, and what
    /// stays on its row that only a later version understands. Sections are written here in their order, "s7 work-item-aging,
    /// new arrivals": an id with its chart, or "new" for one that has no id yet. On a row, an id alone is the section exactly
    /// as the later version stored it.
    /// </summary>
    [TestFixture]
    public class ChangingAMetricsReportOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string Metrics = "metrics";

        private const string Content =
            "id name templateKey createdOn concurrencyToken shownMetricKeys notesInPdf sections { id metricSettings { numbers } } thenAndNow { thenRebuildable } metrics { daysBack from to sections { id chart } }";

        private const string EditOne =
            "mutation EditReport($unit: UnitKey!, $id: Int!, $edit: ReportEdit!) { editReport(unit: $unit, id: $id, edit: $edit) { report { " + Content + " } refusal { reason earliestStart } } }";

        private const string ReadOne =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { " + Content + " } refusal { reason earliestStart } } } }";

        private const string List =
            "query UnitReports($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reports { reports { id name templateKey createdOn thenRebuildable } } reportCreation { blockedByLimit freeLimit blockedTemplateKeys } } }";

        private const string Templates =
            "query ReportTemplates($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportTemplates { today earliestStart minimumLengthDays templates { templateKey metrics { key numbers startingNumbers } charts { key } } } } }";

        private const int TheMetricsReport = 5;

        private const int TheThenAndNowReport = 4;

        private const string StoredToken = "11111111-1111-1111-1111-111111111111";

        private const string AnOlderToken = "33333333-3333-3333-3333-333333333333";

        private const string EverySectionAsStored = "s4, intro, s10, s7, s1, s3";

        private static readonly string[] NoMetricKeys = [];

        private static readonly string[] Wip = ["wip"];

        /// <summary>
        /// What a later version stored for a unit of the lowest level. This version shows s4, s7 and s3. It does not know the
        /// kind of intro and the chart of s10, and the chart of s1 is one only upper units have.
        /// </summary>
        private static readonly Dictionary<string, string> SectionsOfALaterVersion = new()
        {
            ["s4"] = """{"id":"s4","kind":"chart","title":"What we finished","settings":{"chart":"throughput","percentiles":[50,85,92],"list":{"columns":["name","field:12"],"orderBy":"name","first":5}}}""",
            ["intro"] = """{"id":"intro","kind":"text","settings":{"text":"Mind the holidays"}}""",
            ["s10"] = """{"id":"s10","kind":"chart","settings":{"chart":"burn-up","target":120}}""",
            ["s7"] = """{"id":"s7","kind":"chart","settings":{"chart":"work-item-aging","sle":true}}""",
            ["s1"] = """{"id":"s1","kind":"chart","settings":{"chart":"feature-size-process-behaviour","sle":false}}""",
            ["s3"] = """{"id":"s3","kind":"chart","settings":{"chart":"throughput"}}""",
        };

        [TestCase(null, null, 30, EverySectionAsStored, "30 days, 2026-09-03 to 2026-10-02: s4 throughput, s7 work-item-aging, s3 throughput",
            TestName = "A report that is only renamed keeps its days, its sections and everything a later version stored")]
        [TestCase(60, null, 60, EverySectionAsStored, "60 days, 2026-08-04 to 2026-10-02: s4 throughput, s7 work-item-aging, s3 throughput",
            TestName = "Other days back leave the sections and the rest of the range alone")]
        [TestCase(null, "s7 work-item-aging, new arrivals, s4 throughput", 30, "s7, s11 arrivals, s4, intro, s10, s1", "30 days, 2026-09-03 to 2026-10-02: s7 work-item-aging, s11 arrivals, s4 throughput",
            TestName = "Moved, added and removed sections stand as asked, and those this version does not show stay behind them")]
        [TestCase(null, "s3 throughput, s4 throughput", 30, "s3, s4, intro, s10, s1", "30 days, 2026-09-03 to 2026-10-02: s3 throughput, s4 throughput",
            TestName = "Two sections with the same chart keep their own settings when they change places")]
        [TestCase(3650, "new throughput, new throughput", 3650, "s11 throughput, s12 throughput, intro, s10, s1", "3650 days, 2016-10-05 to 2026-10-02: s11 throughput, s12 throughput",
            TestName = "A chart removed and added again starts without the settings it had, over the longest range")]
        public async Task A_change_stores_what_was_asked_and_keeps_everything_else(int? daysBack, string? sections, int storedDaysBack, string storedSections, string answered)
        {
            await GivenAReportOfALaterVersion();

            var answer = await WhenChanged(AChange(daysBack, sections));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ContentIn(answer), Is.EqualTo(answered), $"WHAT: the change was answered {answer}. WHY: the page shows the report it is answered with. HOW: answer the report as it was just saved.");
                await ThenTheRowHolds("Renamed", TheRowOfALaterVersion(storedDaysBack, storedSections), IdsIn(storedSections));
            }
        }

        [TestCase(1, "s1 throughput, s2 arrivals, s3 work-item-aging", "s1 throughput, s2 arrivals, new work-item-aging", "s1 throughput, s2 arrivals, s4 work-item-aging",
            TestName = "A section added in the change that removes the last one gets an id the report never had")]
        [TestCase(3, "s1 feature-size-process-behaviour", "s1 feature-size-process-behaviour, new feature-size-process-behaviour", "s1 feature-size-process-behaviour, s2 feature-size-process-behaviour",
            TestName = "A chart only upper units have can be kept and added in the report of an upper unit")]
        public async Task A_changed_report_holds_the_charts_its_unit_has_each_with_an_id_of_its_own(int level, string stored, string asked, string expected)
        {
            await GivenAMetricsReport(level, ARowOfThisVersion(stored), IdsIn(stored));

            var answer = await WhenChanged(AChange(null, asked), level);

            await ThenTheRowHolds("Renamed", ARowOfThisVersion(expected), IdsIn(expected), answer);
        }

        [Test]
        public async Task Another_choice_about_notes_is_stored_and_changes_nothing_else()
        {
            await GivenAReportOfALaterVersion();
            var change = AChange(null, null);
            change["notesInPdf"] = "WITHOUT_NAMES";

            var answer = await WhenChanged(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ChangedReportIn(answer)?["notesInPdf"]?.GetValue<string>(), Is.EqualTo("WITHOUT_NAMES"), $"WHAT: the change was answered {answer}. WHY: whether notes are printed is a setting of every report, whatever its type. HOW: store and answer the choice outside the type.");
                await ThenTheRowHolds("Renamed", TheRowOfALaterVersion(30, EverySectionAsStored, "without-names"), IdsIn(EverySectionAsStored));
            }
        }

        [TestCase(null, "s7 work-item-aging, s99 throughput", "UNKNOWN_SECTION", TestName = "A section the report does not hold is refused")]
        [TestCase(null, "s7 work-item-aging, intro throughput", "UNKNOWN_SECTION", TestName = "A section of a kind this version does not know cannot be named")]
        [TestCase(null, "s7 work-item-aging, s1 feature-size-process-behaviour", "UNKNOWN_SECTION", TestName = "A stored section whose chart the unit's level lacks cannot be named")]
        [TestCase(null, "s7 throughput", "UNKNOWN_SECTION", TestName = "A stored section cannot be given another chart")]
        [TestCase(null, "s7 work-item-aging, s7 work-item-aging", "DUPLICATE_SECTION", TestName = "A stored section named twice is refused")]
        [TestCase(null, "", "NO_SECTION", TestName = "A report cannot lose its last shown section, also when it holds others this version does not show")]
        [TestCase(null, "s7 work-item-aging, new burn-up", "UNKNOWN_CHART", TestName = "A chart this version does not know cannot be added")]
        [TestCase(null, "s7 work-item-aging, new feature-size-process-behaviour", "CHART_NOT_ON_THIS_LEVEL", TestName = "A chart the unit's level lacks cannot be added")]
        [TestCase(0, "s7 work-item-aging", "RANGE_OUT_OF_BOUNDS", TestName = "A report cannot be changed to no day back")]
        [TestCase(3651, null, "RANGE_OUT_OF_BOUNDS", TestName = "A report cannot be changed to one day more than the longest range")]
        public async Task A_change_that_cannot_be_made_is_refused_with_its_reason_and_changes_nothing(int? daysBack, string? sections, string reason)
        {
            await GivenAReportOfALaterVersion();
            var before = await TheStoredRow(TheMetricsReport);

            var answer = await WhenChanged(AChange(daysBack, sections));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsRefusedFor(answer, reason);
                Assert.That(await TheStoredRow(TheMetricsReport), Is.EqualTo(before), "WHAT: a refused change changed the row. WHY: a refusal changes nothing, its new name included. HOW: judge the days and every section before writing.");
            }
        }

        [Test]
        public async Task Sections_chosen_on_an_outdated_report_are_refused_and_the_other_persons_choice_stays()
        {
            await GivenAReportOfALaterVersion();
            var before = await TheStoredRow(TheMetricsReport);
            var change = AChange(60, "s7 work-item-aging");
            change["concurrencyToken"] = AnOlderToken;

            var answer = await WhenChanged(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), TheSampleOf("outdated")), Is.True, $"WHAT: the outdated change was answered {answer}. WHY: the wizard says that someone else changed the report. HOW: hold this type to the token the change was made on, as every other.");
                Assert.That(await TheStoredRow(TheMetricsReport), Is.EqualTo(before), "WHAT: the outdated change overwrote the report. WHY: the other person's choice must stay. HOW: save only while the token is the one the change was made on.");
            }
        }

        [TestCase("charts for a Then & Now report", TestName = "Changing the charts of a Then & Now report is a mistake of the caller")]
        [TestCase("numbers for a metrics report", TestName = "Changing the numbers of a metric in a metrics report is a mistake of the caller")]
        [TestCase("shown metrics for a metrics report", TestName = "Changing the shown metrics of a metrics report is a mistake of the caller")]
        public async Task A_change_meant_for_another_type_of_report_is_an_invalid_request_and_changes_nothing(string mistake)
        {
            await GivenAReportOfALaterVersion();
            await Seed(context => context.Reports.Add(AThenAndNowReport.On(new UnitId(LevelId.FromNumber(1), 7))));
            var (id, change) = TheMistake(mistake);
            var before = await TheStoredRow(id);

            var answer = await WhenChanged(change, id: id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>(), Is.EqualTo("invalid-request"), $"WHAT: the change was answered {answer}. WHY: the app never sends it, so it is no refusal a screen words. HOW: answer the error invalid-request when the content does not belong to the type of the stored report.");
                Assert.That(await TheStoredRow(id), Is.EqualTo(before), "WHAT: a mistaken change changed the row. WHY: it is not known what the caller wanted. HOW: judge the request before changing anything.");
            }
        }

        [Test]
        public async Task Charts_for_a_report_of_another_unit_are_answered_as_not_found()
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(1, 7);
            await GivenAUnit(3, 12, AThenAndNowReport);

            var answer = await WhenChanged(AChange(60, null), id: TheThenAndNowReport);

            ThenItIsRefusedFor(answer, "NOT_FOUND");
        }

        [TestCase("""{"range":{"from":"2026-01-01","to":"2026-03-31"},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"throughput"}}]}""", TestName = "A report over a fixed period, which only a later version has, cannot be given days back")]
        [TestCase("""{"range":{"daysBack":30,"daysBack":90},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"throughput"}}]}""", TestName = "A report whose row names its days back twice cannot be changed")]
        [TestCase("""{"range":{"daysBack":30},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"throughput","sle":true,"sle":false}}]}""", TestName = "A report whose row names a setting twice cannot be changed")]
        public async Task A_report_this_version_cannot_read_safely_is_refused_as_made_by_a_later_one_and_not_overwritten(string stored)
        {
            await GivenAMetricsReport(1, stored, "s1");
            var before = await TheStoredRow(TheMetricsReport);

            var answer = await WhenChanged(AChange(60, "s1 throughput, new arrivals"));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsRefusedFor(answer, "TEMPLATE_NOT_SUPPORTED");
                Assert.That(await TheStoredRow(TheMetricsReport), Is.EqualTo(before), "WHAT: the change overwrote what this version cannot read. WHY: the later version still shows it, and nobody was told that it is lost. HOW: refuse to change such a report before writing.");
            }
        }

        [Test]
        public async Task The_answers_the_frontend_is_tested_with_are_the_answers_the_server_gives()
        {
            await GivenAMetricsReport(
                1,
                """{"range":{"daysBack":90},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"cycle-time-scatterplot"}},{"id":"s2","kind":"chart","settings":{"chart":"work-item-aging"}},{"id":"s3","kind":"chart","settings":{"chart":"cycle-time-scatterplot"}},{"id":"s4","kind":"text","settings":{"text":"Mind the holidays"}}],"notesInPdf":"with-names"}""",
                "s1", "s2", "s3", "s4");
            var change = AChange(60, "s2 work-item-aging, s1 cycle-time-scatterplot, new cycle-time-scatterplot");
            change["name"] = "How we did";

            (string Name, string Answer)[] answers =
            [
                ("templates", await WhenAsked(Alex, Templates, Unit(1))),
                ("list", await WhenAsked(Alex, List, Unit(1))),
                ("report", await WhenAsked(Alex, ReadOne, new Dictionary<string, object?>(Unit(1)) { ["id"] = TheMetricsReport })),
                ("edited", WithTheTokenOfTheSample(await WhenChanged(change))),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, answer) in answers)
                {
                    Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), TheSampleOf(name)), Is.True, $"WHAT: the answer '{name}' was {answer}. WHY: the frontend's tests read the sample, and prove nothing about an answer the server does not give. HOW: give its content, or change the sample together with the frontend.");
                }
            }
        }

        // --- Given ---

        /// <summary>It captured the metric it shows, so a change of it is refused only for what the scenario does.</summary>
        private static ReportToStore AThenAndNowReport => new(TheThenAndNowReport, "Engagement start")
        {
            ConcurrencyToken = Guid.Parse(StoredToken),
            ShownMetricKeys = Wip,
            Captures = new Dictionary<string, JsonObject> { ["wip"] = JsonNode.Parse("""{"average":{"value":7,"sampleSize":30}}""")!.AsObject() },
        };

        private Task GivenAReportOfALaterVersion() => GivenAMetricsReport(1, TheRowOfALaterVersion(30, EverySectionAsStored), IdsIn(EverySectionAsStored));

        /// <summary>A metrics report on Checkout 1-7 or Checkout 3-12, as this or another version of Lighthouse left it on the row.</summary>
        private async Task GivenAMetricsReport(int level, string payload, params string[] sectionIds)
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(level, NumberOn(level), new ReportToStore(TheMetricsReport, "How we are doing") { Template = Metrics, ShownMetricKeys = sectionIds, ConcurrencyToken = Guid.Parse(StoredToken) });
            await InTheDatabase(context => context.Database.ExecuteSqlAsync($"UPDATE \"Reports\" SET \"TemplatePayloadJson\" = {payload} WHERE \"Id\" = {TheMetricsReport}"));
        }

        private static string TheRowOfALaterVersion(int daysBack, string sections, string notesInPdf = "with-initials")
            => $$"""{"theme":"dark","range":{"daysBack":{{daysBack}},"calendar":"working-days"},"sections":[{{Stored(sections)}}],"notesInPdf":"{{notesInPdf}}"}""";

        private static string ARowOfThisVersion(string sections) => $$"""{"range":{"daysBack":90},"sections":[{{Stored(sections)}}]}""";

        private static string Stored(string sections)
            => string.Join(",", sections.Split(", ").Select(section => section.Split(' ') is [var id, var chart]
                ? $$$"""{"id":"{{{id}}}","kind":"chart","settings":{"chart":"{{{chart}}}"}}"""
                : SectionsOfALaterVersion[section]));

        private static string[] IdsIn(string sections) => [.. sections.Split(", ").Select(section => section.Split(' ')[0])];

        // --- What a caller sends ---

        private static int NumberOn(int level) => level == 1 ? 7 : 12;

        private static Dictionary<string, object?> Unit(int level) => new() { ["level"] = level, ["number"] = NumberOn(level) };

        /// <summary>A change that names the days and the sections only where they are given.</summary>
        private static Dictionary<string, object?> AChange(int? daysBack, string? sections)
        {
            var change = new Dictionary<string, object?> { ["name"] = "Renamed", ["shownMetricKeys"] = NoMetricKeys, ["concurrencyToken"] = StoredToken };
            var metrics = new Dictionary<string, object?>();
            if (daysBack is { } days)
            {
                metrics["daysBack"] = days;
            }

            if (sections is not null)
            {
                metrics["sections"] = sections.Split(", ", StringSplitOptions.RemoveEmptyEntries).Select(section => section.Split(' ')).Select(ASection).ToList();
            }

            if (metrics.Count > 0)
            {
                change[Metrics] = metrics;
            }

            return change;
        }

        private static Dictionary<string, object?> ASection(string[] idAndChart)
            => new() { ["id"] = idAndChart[0] == "new" ? null : idAndChart[0], ["chart"] = idAndChart[1] };

        private static (int Id, Dictionary<string, object?> Change) TheMistake(string mistake)
        {
            var change = AChange(null, null);
            switch (mistake)
            {
                case "charts for a Then & Now report":
                    change = AChange(60, "new throughput");
                    change["shownMetricKeys"] = Wip;
                    return (TheThenAndNowReport, change);
                case "numbers for a metrics report":
                    change["sections"] = new List<Dictionary<string, object?>> { new() { ["id"] = "wip" } };
                    return (TheMetricsReport, change);
                case "shown metrics for a metrics report":
                    change["shownMetricKeys"] = Wip;
                    return (TheMetricsReport, change);
                default:
                    throw new ArgumentOutOfRangeException(nameof(mistake), mistake, "No such mistake.");
            }
        }

        // --- When ---

        private Task<string> WhenChanged(Dictionary<string, object?> change, int level = 1, int id = TheMetricsReport)
            => WhenAsked(Alex, EditOne, new Dictionary<string, object?> { ["unit"] = Unit(level), ["id"] = id, ["edit"] = change });

        // --- Reading the answers ---

        private static JsonNode? ChangedReportIn(string answer) => JsonNode.Parse(answer)?["data"]?["editReport"]?["report"];

        /// <summary>The days and the sections answered, or the whole answer when it holds none, so a failure shows why.</summary>
        private static string ContentIn(string answer)
            => ChangedReportIn(answer)?[Metrics] is JsonObject metrics
                ? $"{metrics["daysBack"]} days, {metrics["from"]} to {metrics["to"]}: {string.Join(", ", metrics["sections"]!.AsArray().Select(section => $"{section!["id"]} {section["chart"]}"))}"
                : answer;

        private static void ThenItIsRefusedFor(string answer, string reason)
        {
            var refused = new JsonObject { ["data"] = new JsonObject { ["editReport"] = new JsonObject { ["report"] = null, ["refusal"] = new JsonObject { ["reason"] = reason, ["earliestStart"] = null } } } };
            Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), refused), Is.True, $"WHAT: the change was answered {answer}. WHY: the wizard words the refusal by its reason, here {reason}. HOW: judge the change against what is stored, and name the reason.");
        }

        private static JsonNode? TheSampleOf(string name) => JsonNode.Parse(TheSample("metrics-report-change-answers.json"))![name];

        /// <summary>Every save makes a new token, so the sample cannot name the one of this run.</summary>
        private static string WithTheTokenOfTheSample(string answer)
        {
            var content = JsonNode.Parse(answer)!;
            if (content["data"]?["editReport"]?["report"] is { } report)
            {
                report["concurrencyToken"] = ChangedReportIn(TheSampleOf("edited")!.ToJsonString())!["concurrencyToken"]!.GetValue<string>();
            }

            return content.ToJsonString();
        }

        // --- The rows of the scenario's own database ---

        private async Task ThenTheRowHolds(string name, string payload, string[] sectionIds, string answer = "")
        {
            var row = await InTheDatabase(context => context.Reports.AsNoTracking().SingleAsync(report => report.Id == TheMetricsReport));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.Name, Is.EqualTo(name), $"WHAT: the report is called {row.Name} {answer}. WHY: every change here also renames it. HOW: store the name asked for.");
                Assert.That(JsonNode.DeepEquals(JsonNode.Parse(row.TemplatePayloadJson), JsonNode.Parse(payload)), Is.True, $"WHAT: the row holds {row.TemplatePayloadJson} where {payload} was expected {answer}. WHY: only what was asked may change, and what a later version stored is shown again after the next update. HOW: change the stored tree instead of writing it anew, keep the sections this version does not show behind the others, and number a new one above every stored one.");
                Assert.That(JsonNode.Parse(row.ShownMetricKeysJson)!.AsArray().Select(id => id!.GetValue<string>()), Is.EqualTo(sectionIds), $"WHAT: the row names the sections {row.ShownMetricKeysJson}. WHY: the list names every stored section in its order, for this and for later versions. HOW: write it from the sections as they are stored after the change.");
            }
        }

        private Task<string> TheStoredRow(int id)
            => InTheDatabase(async context =>
            {
                var report = await context.Reports.AsNoTracking().SingleAsync(candidate => candidate.Id == id);
                return $"{report.Name} {report.ShownMetricKeysJson} {report.TemplatePayloadJson} {report.ConcurrencyToken}";
            });

        private async Task<T> InTheDatabase<T>(Func<LighthouseAppContext, Task<T>> step)
        {
            using var scope = TheHarness.NewScope();
            return await step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }
}
