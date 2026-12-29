using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// A report made of picked charts over a number of days back, over the GraphQL schema: which charts a unit is offered,
    /// what a report holds on the day it is read, what is refused, and what is stored. The content of such a report is
    /// written here as "90 days, 2026-07-05 to 2026-10-02: s1 throughput, s2 arrivals", its sections in the order answered.
    /// </summary>
    [TestFixture]
    public class MetricsReportsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string Metrics = "metrics";

        private const string ThenAndNow = "then-and-now";

        private const string MetricsContent = "metrics { daysBack from to sections { id chart } }";

        private const string Content =
            "id name templateKey createdOn concurrencyToken shownMetricKeys notesInPdf sections { id metricSettings { numbers } } thenAndNow { thenRebuildable } " + MetricsContent;

        private const string WhatMayBeCreated = "reportCreation { blockedByLimit freeLimit blockedTemplateKeys }";

        private const string Listed = "reports { reports { id name templateKey createdOn thenRebuildable } }";

        private const string Offered = "reportTemplates { today earliestStart minimumLengthDays templates { templateKey metrics { key numbers startingNumbers } charts { key } } }";

        private const string ReadOne =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { " + Content + " } refusal { reason earliestStart } } } }";

        private const string List = "query UnitReports($level: Int!, $number: Int!) { unit(level: $level, number: $number) { " + Listed + " " + WhatMayBeCreated + " } }";

        private const string Templates = "query ReportTemplates($level: Int!, $number: Int!) { unit(level: $level, number: $number) { " + Offered + " } }";

        private const string Everything =
            "query Everything($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { " + Listed + " " + WhatMayBeCreated + " " + Offered + " report(id: $id) { report { " + Content + " } refusal { reason earliestStart } } } }";

        private const string CreateOne =
            "mutation CreateReport($unit: UnitKey!, $report: NewReport!) { createReport(unit: $unit, report: $report) { report { id } refusal { reason earliestStart } } }";

        private const string CreateSeveral =
            "mutation CreateReports($units: [UnitKey!]!, $report: NewReport!) { createReports(units: $units, report: $report) { outcomes { level number unitName reportId refusal { reason earliestStart } } refusal { reason earliestStart } } }";

        private const string StoredToken = "11111111-1111-1111-1111-111111111111";

        private const string OnlyThroughput = """{"range":{"daysBack":90},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"throughput"}}]}""";

        private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        private static readonly DateTimeOffset MorningOfThe2ndOfOctober2026 = new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero);

        // Half past midnight on the 3rd in Zurich, where the instance stands.
        private static readonly DateTimeOffset LateOnThe2ndOfOctober2026InUtc = new(2026, 10, 2, 22, 30, 0, TimeSpan.Zero);

        private static readonly DateTimeOffset TheFirstOfMarchOfALeapYear = new(2028, 3, 1, 9, 0, 0, TimeSpan.Zero);

        private static readonly string[] NoMetricKeys = [];

        private static readonly string[] Wip = ["wip"];

        private static readonly string[] Blocked = ["blockedByLimit=False []", "blockedByLimit=False [then-and-now]", "blockedByLimit=True [metrics then-and-now]"];

        private static readonly (int Level, int Number)[] TwoUnits = [(1, 7), (3, 12)];

        private readonly FakeLighthouseClock clock = new(MorningOfThe2ndOfOctober2026, Zurich);

        // What the schema's container was built from, kept so a scenario can reach the rows of its own database.
        private IServiceCollection? registered;

        [TestCase(1, "leaf", TestName = "A unit of the lowest level is offered the 22 charts of its Metrics tab, for the metrics report only")]
        [TestCase(3, "upper", TestName = "An upper unit is offered the 23 charts of its Metrics tab, for the metrics report only")]
        public async Task A_unit_is_offered_exactly_the_charts_its_level_has(int level, string role)
        {
            await GivenTheUnits();

            var answer = await WhenAsked(Alex, Templates, Unit(level, NumberOn(level)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ChartsOfferedBy(answer, Metrics), Is.EquivalentTo(TheChartsDrawnOn(role)), $"WHAT: the choices of a new report were answered {answer}. WHY: a chart offered and not drawn is an empty section, and one drawn and not offered cannot be picked; report-charts.json holds the browser to the same names. HOW: answer the closed list of charts for the unit's level, or change that file together with the browser.");
                Assert.That(ChartsOfferedBy(answer, ThenAndNow), Is.Empty, $"WHAT: the choices of a new report were answered {answer}. WHY: a Then & Now report holds no charts. HOW: answer an empty list for it.");
            }
        }

        [TestCase(1, 1, "work-item-aging", "1 days, 2026-10-02 to 2026-10-02: s1 work-item-aging", TestName = "One day back is today alone")]
        [TestCase(1, 90, "throughput,arrivals,throughput", "90 days, 2026-07-05 to 2026-10-02: s1 throughput, s2 arrivals, s3 throughput", TestName = "One chart can be in a report twice, with an id for each place")]
        [TestCase(1, 3650, "every chart, last first", "3650 days, 2016-10-05 to 2026-10-02: ", TestName = "Every chart of the lowest level is accepted in the order asked, over the longest range")]
        [TestCase(3, 90, "every chart, last first", "90 days, 2026-07-05 to 2026-10-02: ", TestName = "Every chart of an upper level is accepted in the order asked")]
        public async Task A_new_report_holds_the_picked_charts_in_their_order_over_the_days_up_to_today(int level, int daysBack, string picked, string expected)
        {
            await GivenTheUnits();
            var everyChart = picked.StartsWith("every", StringComparison.Ordinal);
            string[] charts = everyChart ? [.. TheChartsDrawnOn(level == 1 ? "leaf" : "upper").Reverse()] : picked.Split(',');
            var content = everyChart ? expected + Numbered(charts) : expected;

            var created = await WhenCreated(level, AMetricsReport(daysBack, charts));
            var id = await TheOnlyReportOf(level, created);
            var read = await WhenItIsRead(level, id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ContentIn(read), Is.EqualTo(content), $"WHAT: the report reads as {ContentIn(read)}. WHY: it shows what was picked, in that order, and its days end today, today included. HOW: keep the sections as a list, give each an id of its own, and go back one day less than the number of days.");
                Assert.That(await TheStoredContent(id), Is.EqualTo($"{daysBack} days: {Numbered(charts)}; order {string.Join(' ', Enumerable.Range(1, charts.Length).Select(place => $"s{place}"))}"), "WHAT: the row holds something else than the days back, the sections and their ids in order. WHY: other versions of Lighthouse read this row. HOW: store range.daysBack, the sections with id, kind and settings.chart, and the ids as the list of what is shown.");
            }
        }

        [Test]
        public async Task A_report_read_on_a_later_day_covers_the_days_up_to_that_day()
        {
            await GivenTheUnits();
            var id = await TheOnlyReportOf(1, await WhenCreated(1, AMetricsReport(90, "throughput")));

            var onTheDayItWasMade = await WhenItIsRead(1, id);
            clock.SetInstant(LateOnThe2ndOfOctober2026InUtc);
            var justAfterMidnight = await WhenItIsRead(1, id);
            clock.SetInstant(TheFirstOfMarchOfALeapYear);
            var twoWintersLater = await WhenItIsRead(1, id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ContentIn(onTheDayItWasMade), Is.EqualTo("90 days, 2026-07-05 to 2026-10-02: s1 throughput"), $"WHAT: on the day it was made the report was answered {onTheDayItWasMade}. WHY: its days end today. HOW: work the days out from the number of days back.");
                Assert.That(ContentIn(justAfterMidnight), Is.EqualTo("90 days, 2026-07-06 to 2026-10-03: s1 throughput"), $"WHAT: half an hour into the next day the report was answered {justAfterMidnight}. WHY: it always covers the days up to today, on the calendar of the instance. HOW: store the number of days, never the days, and take today from the instance's clock.");
                Assert.That(ContentIn(twoWintersLater), Is.EqualTo("90 days, 2027-12-03 to 2028-03-01: s1 throughput"), $"WHAT: on the first of March of a leap year the report was answered {twoWintersLater}. WHY: 90 days are 90 days, the 29th of February included. HOW: count days, not months.");
            }
        }

        [TestCase(90, "", "NO_SECTION", TestName = "A report without a section is refused")]
        [TestCase(90, "throughput,burn-up", "UNKNOWN_CHART", TestName = "A chart this version does not know is refused, also behind a known one")]
        [TestCase(90, "throughput,feature-size-process-behaviour", "CHART_NOT_ON_THIS_LEVEL", TestName = "A chart only upper units have is refused for a unit of the lowest level")]
        [TestCase(0, "throughput", "RANGE_OUT_OF_BOUNDS", TestName = "No day back is refused")]
        [TestCase(3651, "throughput", "RANGE_OUT_OF_BOUNDS", TestName = "One day more than the longest range is refused")]
        public async Task A_report_that_could_not_be_shown_is_refused_with_its_reason_and_not_stored(int daysBack, string charts, string reason)
        {
            await GivenTheUnits();

            var created = await WhenCreated(1, AMetricsReport(daysBack, charts.Split(',', StringSplitOptions.RemoveEmptyEntries)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReasonIn(created), Is.EqualTo(reason), $"WHAT: the creation was answered {created}. WHY: the wizard words the refusal by its reason. HOW: judge the days and every section before anything is stored.");
                Assert.That(await HowManyAreStored(), Is.Zero, "WHAT: a refused report was stored. WHY: a refusal changes nothing. HOW: refuse before writing.");
            }
        }

        [TestCase("thenAndNow", TestName = "Charts together with the windows of a Then & Now report are a mistake of the caller")]
        [TestCase("sections", TestName = "Charts together with the numbers of a metric are a mistake of the caller")]
        [TestCase("shownMetricKeys", TestName = "Charts together with shown metrics are a mistake of the caller")]
        [TestCase("nothing at all", TestName = "A metrics report that names neither days nor charts is a mistake of the caller")]
        [TestCase("then-and-now", TestName = "A Then & Now report that names charts is a mistake of the caller")]
        public async Task A_request_that_mixes_two_types_is_an_invalid_request_and_stores_nothing(string mistake)
        {
            await GivenTheUnits();
            var report = AReportWithTheMistake(mistake);

            var one = await WhenCreated(1, report);
            var several = await WhenCreatedForSeveral(report);

            using (Assert.EnterMultipleScope())
            {
                foreach (var answer in new[] { one, several })
                {
                    Assert.That(JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>(), Is.EqualTo("invalid-request"), $"WHAT: the request was answered {answer}. WHY: the app never sends it, so it is no refusal a screen words. HOW: answer the error invalid-request when the content does not belong to the type named, for one unit and for several.");
                }

                Assert.That(await HowManyAreStored(), Is.Zero, "WHAT: a mistaken request stored a report. WHY: it is not known what the caller wanted. HOW: judge the request before creating.");
            }
        }

        [TestCase(null, "NONE", "nothing", TestName = "A metrics report prints no notes until somebody asks for them")]
        [TestCase("WITH_NAMES", "WITH_NAMES", "\"with-names\"", TestName = "A metrics report prints its notes with the names of their authors when asked")]
        [TestCase("WITHOUT_NAMES", "WITHOUT_NAMES", "\"without-names\"", TestName = "A metrics report prints its notes without names when asked")]
        public async Task The_choice_about_notes_is_kept_for_a_metrics_report_too(string? chosen, string expected, string stored)
        {
            await GivenTheUnits();
            var report = AMetricsReport(90, "throughput");
            if (chosen is not null)
            {
                report["notesInPdf"] = chosen;
            }

            var id = await TheOnlyReportOf(1, await WhenCreated(1, report));
            var read = await WhenItIsRead(1, id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReportIn(read)?["notesInPdf"]?.GetValue<string>() ?? read, Is.EqualTo(expected), $"WHAT: the report was answered {read}. WHY: whether notes are printed is a setting of every report, whatever its type. HOW: keep and read the choice outside the type.");
                Assert.That((await TheStoredPayload(id))["notesInPdf"]?.ToJsonString() ?? "nothing", Is.EqualTo(stored), "WHAT: the row holds the choice in other words. WHY: other versions read the words a Then & Now report uses. HOW: write the same member for every type, and only when the choice is named.");
            }
        }

        [Test]
        public async Task A_report_of_a_later_version_opens_without_what_is_unknown_and_reading_leaves_its_row_alone()
        {
            const string stored = """{"range":{"daysBack":30},"sections":[{"id":"s4","kind":"chart","settings":{"chart":"throughput"}},{"id":"s2","kind":"text","settings":{"text":"Mind the holidays"}},{"id":"s5","kind":"chart","settings":{"chart":"burn-up"}},{"id":"s1","kind":"chart","settings":{"chart":"feature-size-process-behaviour"}},{"id":"s9","kind":"chart","settings":{"chart":"work-item-aging","sle":true}}],"theme":"dark"}""";
            await GivenTheUnits();
            await GivenAStoredMetricsReport(5, "Made by a later version", stored, "s4", "s2", "s5", "s1", "s9");
            var before = await TheStoredRow(5);

            var read = await WhenItIsRead(1, 5);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ContentIn(read), Is.EqualTo("30 days, 2026-09-03 to 2026-10-02: s4 throughput, s9 work-item-aging"), $"WHAT: the report was answered {read}. WHY: it opens without the kind, the chart and the chart of another level this unit cannot show, and the others keep their ids. HOW: skip what is not understood.");
                Assert.That(await TheStoredRow(5), Is.EqualTo(before), "WHAT: reading changed the row. WHY: the later version still shows what this one skips. HOW: skip in the answer only.");
            }
        }

        [TestCase("""{"from":"2026-01-01","to":"2026-03-31"}""", TestName = "A report over a fixed period, which only a later version has, says so")]
        [TestCase("\"last-quarter\"", TestName = "A report whose range is a word says that a later version made it")]
        [TestCase("""{"daysBack":"ninety"}""", TestName = "A report whose days back are no number says that a later version made it")]
        public async Task A_report_whose_range_cannot_be_read_is_listed_and_says_that_a_later_version_made_it(string range)
        {
            await GivenTheUnits();
            await GivenAStoredMetricsReport(5, "Made by a later version", OnlyThroughput.Replace("""{"daysBack":90}""", range, StringComparison.Ordinal), "s1");

            var read = await WhenItIsRead(1, 5);
            var list = await WhenAsked(Alex, List, Unit(1, 7));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(JsonNode.DeepEquals(JsonNode.Parse(read), JsonNode.Parse("""{"data":{"unit":{"report":{"report":null,"refusal":{"reason":"TEMPLATE_NOT_SUPPORTED","earliestStart":null}}}}}""")), Is.True, $"WHAT: the report was answered {read}. WHY: without its days it would show numbers for days nobody chose. HOW: refuse to read it, as a Then & Now report without readable windows is refused.");
                Assert.That(DataOf(list)?["unit"]?["reports"]?["reports"]?[0]?["name"]?.GetValue<string>(), Is.EqualTo("Made by a later version"), $"WHAT: the list was answered {list}. WHY: one report that cannot be read must not hide the others, and it can still be deleted. HOW: list it by its name.");
            }
        }

        [Test]
        public async Task The_free_version_allows_one_report_of_each_type_and_names_the_types_that_are_used_up()
        {
            await GivenTheUnits(premium: false);

            var empty = await WhenAsked(Alex, List, Unit(1, 7));
            await Seed(context => context.Reports.Add(TheThenAndNowReport.On(LeafUnit)));
            var withThenAndNow = await WhenAsked(Alex, List, Unit(1, 7));
            var first = await WhenCreated(1, AMetricsReport(90, "throughput"));
            var withBoth = await WhenAsked(Alex, List, Unit(1, 7));
            var second = await WhenCreated(1, AMetricsReport(30, "arrivals"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { empty, withThenAndNow, withBoth }.Select(BlockedIn), Is.EqualTo(Blocked), $"WHAT: with no report, with a Then & Now report and with one of each, what may be created was answered {string.Join(" and ", new[] { empty, withThenAndNow, withBoth }.Select(BlockedIn))}. WHY: the button stays usable while one type is free, and the step for the type names the one that is not. HOW: count per type, name the full ones, and block only when all are full.");
                Assert.That(ReasonIn(first), Is.EqualTo("none"), $"WHAT: the first metrics report was answered {first}. WHY: it is allowed beside the Then & Now report. HOW: count the reports of its own type only.");
                Assert.That(ReasonIn(second), Is.EqualTo("REPORT_CAP_REACHED"), $"WHAT: the second metrics report was answered {second}. WHY: the free version allows one. HOW: hold the new type to the same limit.");
                Assert.That(await HowManyAreStored(), Is.EqualTo(2), "WHAT: the unit holds another number of reports than one of each type. WHY: only the refused one is missing. HOW: store nothing on a refusal.");
            }
        }

        [Test]
        public async Task A_metrics_report_is_neither_offered_nor_made_for_several_units_at_once()
        {
            await GivenTheUnits();

            var options = await WhenAsked(Alex, "{ reportCreationOptions { templates { templateKey } } }");
            var created = await WhenCreatedForSeveral(AMetricsReport(90, "throughput"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DataOf(options)?["reportCreationOptions"]?.ToJsonString(), Is.EqualTo("""{"templates":[{"templateKey":"then-and-now"}]}"""), $"WHAT: the choices for several units were answered {options}. WHY: the wizard for several units has no steps for this type yet. HOW: leave out a type that is for one unit only.");
                Assert.That(DataOf(created)?["createReports"]?["outcomes"]?.AsArray().Select(outcome => $"{outcome!["level"]}/{outcome["number"]} {ReasonOf(outcome)}"), Is.EqualTo(TwoUnits.Select(unit => $"{unit.Level}/{unit.Number} TEMPLATE_NOT_SUPPORTED")), $"WHAT: the run was answered {created}. WHY: what is not offered is not made either, and every unit is told. HOW: refuse the type for each unit of a run.");
                Assert.That(await HowManyAreStored(), Is.Zero, "WHAT: a refused run stored a report. WHY: a refusal changes nothing. HOW: refuse before creating.");
            }
        }

        [Test]
        public async Task A_then_and_now_report_holds_no_days_back_and_no_charts()
        {
            await GivenTheUnits();
            await Seed(context => context.Reports.Add(TheThenAndNowReport.On(LeafUnit)));

            var answer = await WhenAsked(Alex, "{ unit(level: 1, number: 7) { report(id: 4) { report { name " + MetricsContent + " } } } }");

            Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), JsonNode.Parse("""{"data":{"unit":{"report":{"report":{"name":"Engagement start","metrics":null}}}}}""")), Is.True, $"WHAT: a Then & Now report was answered {answer}. WHY: a client tells the two types apart by what they hold. HOW: answer null in metrics for every other type.");
        }

        [Test]
        public async Task A_page_may_ask_the_list_the_choices_and_a_whole_report_in_one_request()
        {
            await GivenTheUnits();
            await GivenAStoredMetricsReport(5, "Flow", OnlyThroughput, "s1");

            var answer = await WhenAsked(Alex, Everything, TheReport(1, 5));

            Assert.That((JsonNode.Parse(answer)?["errors"]?.ToJsonString(), ContentIn(answer), BlockedIn(answer)), Is.EqualTo(((string?)null, "90 days, 2026-07-05 to 2026-10-02: s1 throughput", "blockedByLimit=False []")), $"WHAT: the request was answered {answer}. WHY: a request over the limit on cost is refused whole, and no screen asks for more than this at once. HOW: give the new fields no cost of their own, they come from the row or from a list in memory.");
        }

        [Test]
        public async Task The_answers_the_frontend_is_tested_with_are_the_answers_the_server_gives()
        {
            await GivenTheUnits(premium: false);
            await GivenAStoredMetricsReport(5, "How we are doing", """{"range":{"daysBack":90},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"cycle-time-scatterplot"}},{"id":"s2","kind":"chart","settings":{"chart":"work-item-aging"}},{"id":"s3","kind":"chart","settings":{"chart":"cycle-time-scatterplot"}}],"notesInPdf":"with-names"}""", "s1", "s2", "s3");
            await GivenAStoredMetricsReport(6, "Made by a later version", """{"range":{"daysBack":30},"sections":[{"id":"s1","kind":"text","settings":{"text":"Mind the holidays"}}]}""", "s1");
            var sample = JsonNode.Parse(TheSample("metrics-report-answers.json"))!;

            (string Name, string Answer)[] answers =
            [
                ("templates", await WhenAsked(Alex, Templates, Unit(1, 7))),
                ("list", await WhenAsked(Alex, List, Unit(1, 7))),
                ("report", await WhenItIsRead(1, 5)),
                ("reportOfUnknownSections", await WhenItIsRead(1, 6)),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, answer) in answers)
                {
                    Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), sample[name]), Is.True, $"WHAT: the answer '{name}' was {answer}. WHY: the frontend's tests read the sample, and prove nothing about an answer the server does not give. HOW: give its content, or change the sample together with the frontend.");
                }
            }
        }

        // --- Given ---

        private static UnitId LeafUnit => new(LevelId.FromNumber(1), 7);

        private static ReportToStore TheThenAndNowReport => new(4, "Engagement start");

        private static int NumberOn(int level) => level == 1 ? 7 : 12;

        /// <summary>Checkout 1-7 and Checkout 3-12, without a report, at nine in the morning of 2 Oct 2026. The free version has no access rules.</summary>
        private async Task GivenTheUnits(bool premium = true)
        {
            clock.SetInstant(MorningOfThe2ndOfOctober2026);
            await GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton<ILighthouseClock>(clock);
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures() == premium));
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = premium, GroupClaimName = "groups" }));
                OfferTheTypesLighthouseOffers(services);
                registered = services;
            });
            await GivenAUnit(1, NumberOn(1));
            await GivenAUnit(3, NumberOn(3));
        }

        /// <summary>The types of report are those Lighthouse registers itself, not a list kept for tests.</summary>
        private static void OfferTheTypesLighthouseOffers(IServiceCollection services)
        {
            var lighthouse = new ServiceCollection().AddReports();
            services.RemoveAll<IReportTemplate>();
            foreach (var type in lighthouse.Where(registration => registration.ServiceType == typeof(IReportTemplate)))
            {
                services.Add(type);
            }

            services.TryAdd(lighthouse.Where(registration => registration.ServiceType != typeof(IReportTemplate)));
        }

        /// <summary>A metrics report of Checkout 1-7 as this or another version of Lighthouse left it on the row.</summary>
        private async Task GivenAStoredMetricsReport(int id, string name, string payload, params string[] sectionIds)
        {
            var report = new ReportToStore(id, name) { Template = Metrics, ShownMetricKeys = sectionIds }.On(LeafUnit);
            report.TemplatePayloadJson = payload;
            await Seed(context => context.Reports.Add(report));
            await InTheDatabase(context => context.Database.ExecuteSqlAsync($"UPDATE \"Reports\" SET \"ConcurrencyToken\" = {StoredToken} WHERE \"Id\" = {id}"));
        }

        // --- What a caller sends ---

        private static Dictionary<string, object?> Unit(int level, int number) => new() { ["level"] = level, ["number"] = number };

        private static Dictionary<string, object?> TheReport(int level, int id) => new(Unit(level, NumberOn(level))) { ["id"] = id };

        private static Dictionary<string, object?> AMetricsReport(int daysBack, params string[] charts) => new()
        {
            ["templateKey"] = Metrics,
            ["name"] = "How we are doing",
            ["shownMetricKeys"] = NoMetricKeys,
            [Metrics] = new Dictionary<string, object?>
            {
                ["daysBack"] = daysBack,
                ["sections"] = charts.Select(chart => new Dictionary<string, object?> { ["chart"] = chart }).ToList(),
            },
        };

        private static Dictionary<string, object?> AReportWithTheMistake(string mistake)
        {
            var windows = new Dictionary<string, object?> { ["thenEndDate"] = "2026-07-31", ["thenLengthDays"] = 30 };
            var report = AMetricsReport(90, "throughput");
            switch (mistake)
            {
                case "thenAndNow":
                    report["thenAndNow"] = windows;
                    break;
                case "sections":
                    report["sections"] = new List<Dictionary<string, object?>> { new() { ["id"] = "wip" } };
                    break;
                case "shownMetricKeys":
                    report["shownMetricKeys"] = Wip;
                    break;
                case "nothing at all":
                    report.Remove(Metrics);
                    break;
                case ThenAndNow:
                    report["templateKey"] = ThenAndNow;
                    report["shownMetricKeys"] = Wip;
                    report["thenAndNow"] = windows;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mistake), mistake, "No such mistake.");
            }

            return report;
        }

        // --- When ---

        private Task<string> WhenCreated(int level, Dictionary<string, object?> report)
            => WhenAsked(Alex, CreateOne, new Dictionary<string, object?> { ["unit"] = Unit(level, NumberOn(level)), ["report"] = report });

        private Task<string> WhenCreatedForSeveral(Dictionary<string, object?> report)
            => WhenAsked(Alex, CreateSeveral, new Dictionary<string, object?> { ["units"] = TwoUnits.Select(unit => Unit(unit.Level, unit.Number)).ToList(), ["report"] = report });

        private Task<string> WhenItIsRead(int level, int id) => WhenAsked(Alex, ReadOne, TheReport(level, id));

        // --- Reading the answers ---

        private static JsonNode? DataOf(string answer) => JsonNode.Parse(answer)?["data"];

        private static JsonNode? ReportIn(string answer) => DataOf(answer)?["unit"]?["report"]?["report"];

        /// <summary>The days and the sections answered, or the whole answer when it holds none, so a failure shows why.</summary>
        private static string ContentIn(string answer)
            => ReportIn(answer)?[Metrics] is JsonObject metrics
                ? $"{metrics["daysBack"]} days, {metrics["from"]} to {metrics["to"]}: {string.Join(", ", metrics["sections"]!.AsArray().Select(section => $"{section!["id"]} {section["chart"]}"))}"
                : answer;

        /// <summary>Whether no report can be created at all, and which types are used up, or the whole answer when it does not say.</summary>
        private static string BlockedIn(string answer)
            => DataOf(answer)?["unit"]?["reportCreation"] is JsonObject creation
                ? $"blockedByLimit={creation["blockedByLimit"]!.GetValue<bool>()} [{string.Join(' ', creation["blockedTemplateKeys"]!.AsArray().Select(key => key!.GetValue<string>()).Order(StringComparer.Ordinal))}]"
                : answer;

        private static IReadOnlyList<string> ChartsOfferedBy(string answer, string type)
        {
            var offered = DataOf(answer)?["unit"]?["reportTemplates"]?["templates"]?.AsArray().SingleOrDefault(template => template!["templateKey"]!.GetValue<string>() == type)?["charts"];
            return offered is JsonArray charts ? [.. charts.Select(chart => chart!["key"]!.GetValue<string>())] : [$"no charts are named for {type}"];
        }

        /// <summary>Why the creation was refused, "none" where it was not, or the whole answer when it holds neither.</summary>
        private static string ReasonIn(string answer) => DataOf(answer)?["createReport"] is { } payload ? ReasonOf(payload) : answer;

        private static string ReasonOf(JsonNode payload) => payload["refusal"]?["reason"]?.GetValue<string>() ?? "none";

        private static IReadOnlyList<string> TheChartsDrawnOn(string role)
            => [.. JsonNode.Parse(TheSample("report-charts.json"))![role]!.AsArray().Select(chart => chart!.GetValue<string>())];

        private static string Numbered(IEnumerable<string> charts) => string.Join(", ", charts.Select((chart, place) => $"s{place + 1} {chart}"));

        private async Task<int> TheOnlyReportOf(int level, string created)
        {
            var listed = JsonNode.Parse(await WhenTheReportsAreAsked(Alex, level, NumberOn(level)))!["data"]!["unit"]!["reports"]!["reports"]!.AsArray();
            Assert.That(listed, Has.Count.EqualTo(1), $"WHAT: the creation was answered {created}, and the unit on level {level} holds {listed.Count} reports. WHY: these charts and days are allowed, so the unit gets its report. HOW: offer the type metrics and store what was picked.");
            return listed[0]!["id"]!.GetValue<int>();
        }

        // --- The rows of the scenario's own database ---

        /// <summary>The days back, the sections and the order stored, or the whole row when it holds them in another form.</summary>
        private async Task<string> TheStoredContent(int id)
        {
            var payload = await TheStoredPayload(id);
            var shown = JsonNode.Parse(await InTheDatabase(async context => (await context.Reports.AsNoTracking().SingleAsync(report => report.Id == id)).ShownMetricKeysJson))!.AsArray();
            return payload["range"]?["daysBack"] is { } daysBack && payload["sections"] is JsonArray sections && sections.All(section => section?["kind"]?.GetValue<string>() == "chart")
                ? $"{daysBack} days: {string.Join(", ", sections.Select(section => $"{section!["id"]} {section["settings"]?["chart"]}"))}; order {string.Join(' ', shown.Select(key => key!.GetValue<string>()))}"
                : payload.ToJsonString();
        }

        private Task<JsonObject> TheStoredPayload(int id)
            => InTheDatabase(async context => JsonNode.Parse((await context.Reports.AsNoTracking().SingleAsync(report => report.Id == id)).TemplatePayloadJson)!.AsObject());

        private Task<string> TheStoredRow(int id)
            => InTheDatabase(async context =>
            {
                var report = await context.Reports.AsNoTracking().SingleAsync(candidate => candidate.Id == id);
                return $"{report.Name} {report.ShownMetricKeysJson} {report.TemplatePayloadJson} {report.ConcurrencyToken}";
            });

        private Task<int> HowManyAreStored() => InTheDatabase(context => context.Reports.CountAsync());

        private async Task<T> InTheDatabase<T>(Func<LighthouseAppContext, Task<T>> step)
        {
            await using var provider = registered!.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            return await step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }
}
