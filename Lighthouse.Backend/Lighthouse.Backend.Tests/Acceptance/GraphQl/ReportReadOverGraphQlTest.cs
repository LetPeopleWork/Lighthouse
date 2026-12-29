using System.Globalization;
using System.Text.Json.Nodes;
using HotChocolate.Language;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// One report as a client reads it from the GraphQL schema: the same content the application answers, on any level; the
    /// same refusal of access for what is there and what is not; only the unit's own reports; and, beside the list, what may
    /// still be created for the unit.
    /// </summary>
    [TestFixture]
    public class ReportReadOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string NotFoundRefusal = """{"data":{"unit":{"report":{"report":null,"refusal":{"reason":"NOT_FOUND","earliestStart":null}}}}}""";

        private const string UnsupportedRefusal = """{"data":{"unit":{"report":{"report":null,"refusal":{"reason":"TEMPLATE_NOT_SUPPORTED","earliestStart":null}}}}}""";

        private const int ANumberNothingHas = 987_654;

        private static readonly string[] EveryMetricAReportCaptures = ["cycle-time", "throughput", "wip", "work-item-age", "arrivals"];

        private static readonly string[] TheReportsAlone = ["reports"];

        private static readonly string[] ReasonsBeyondTheRefusalCodes = ["NOT_FOUND", "CHANGED_MEANWHILE", "NEEDS_PREMIUM", "TOO_MANY"];

        [Test]
        public async Task A_reader_of_units_on_three_levels_opens_each_report_as_the_application_reads_it()
        {
            await GivenAccessRulesAreOn();
            var opened = new List<(string Asked, string Answer, ReportRead AtThePort)>();
            foreach (var (level, number) in new[] { (1, 7), (2, 7), (3, 8) })
            {
                var unit = await GivenAUnit(level, number);
                await GivenInesMayRead(unit);
                var id = await GivenAReportMadeFor(unit, $"Start of level {level}", "wip", "cycle-time");

                var answer = await WhenTheReportIsAsked(Ines, level, number, id);

                opened.Add(($"level {level} number {number}", answer, WhatTheServicePortAnswers(unit, id).Value!));
            }

            using (Assert.EnterMultipleScope())
            {
                foreach (var (asked, answer, atThePort) in opened)
                {
                    Assert.That(atThePort.ThenAndNow!.Metrics.Keys, Is.EqualTo(EveryMetricAReportCaptures), $"the scenario's report of {asked} does not hold every metric");
                    AssertSameContent(answer, AsTheSchemaSaysIt(atThePort), $"WHAT: the report of {asked} was answered {answer}. WHY: a report shows the same name, windows and numbers over every way of reading it. HOW: answer every member of the report as the report queries give it, the metrics and their numbers as lists.");
                }
            }
        }

        [Test]
        public async Task A_reader_gets_a_number_without_a_value_with_its_reason_and_no_metric_that_was_never_captured()
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(3, 12, new ReportToStore(4, "Engagement start")
            {
                ConcurrencyToken = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                ShownMetricKeys = ["cycle-time", "throughput"],
                Captures = new Dictionary<string, JsonObject>
                {
                    ["cycle-time"] = Frozen("""{"p85":{"value":21,"sampleSize":38},"p50":{"absentReason":"no-finished-items"}}"""),
                    ["throughput"] = Frozen("""{"total":{"value":45,"sampleSize":30},"perDay":{"value":1.5,"sampleSize":30}}"""),
                },
            });
            var sample = JsonNode.Parse(TheSample("report-answer.json"))!;

            var answer = await WhenTheReportIsAsked(Alex, 3, 12, 4);

            AssertSameContent(sample.ToJsonString(), AsTheSchemaSaysIt(WhatTheServicePortAnswers(unit, 4).Value!), "the sample no longer says what the application answers for this report");
            AssertSameContent(answer, sample["data"]!["unit"]!["report"]!["report"]!, $"WHAT: the answer was {answer}, not the sample. WHY: the frontend's tests read that sample, and prove nothing about an answer the server does not give; a number without a value keeps its reason, and a metric never captured is not listed. HOW: give the sample's content, or change the sample together with the frontend.");
        }

        [Test]
        public async Task Someone_who_may_not_read_a_unit_is_told_the_same_for_a_report_that_is_there_and_one_that_is_not()
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(2, 7, new ReportToStore(1, "Not for Ines"));
            await GivenInesMayRead(await GivenAUnit(1, 7));

            var stored = await WhenTheReportIsAsked(Ines, 2, 7, 1);
            var missingReport = await WhenTheReportIsAsked(Ines, 2, 7, ANumberNothingHas);
            var missingUnit = await WhenTheReportIsAsked(Ines, 2, ANumberNothingHas, 1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored, Does.Contain("\"code\":\"not-allowed\"").And.Contain("\"unit\":null").And.Not.Contain("Not for Ines"), $"WHAT: Ines, who may not read level 2 number 7, was answered {stored}. WHY: the page says that access is missing and shows nothing of the report. HOW: check the read right on the level asked before anything is read.");
                Assert.That(missingReport, Is.EqualTo(stored), "WHAT: a missing report is refused with another answer than a stored one. WHY: the difference tells somebody without the right which reports exist. HOW: refuse before looking the report up.");
                Assert.That(missingUnit, Is.EqualTo(stored), "WHAT: a missing unit is refused with another answer than a stored one. WHY: the difference tells somebody without the right which units exist. HOW: refuse before looking the unit up.");
            }
        }

        [Test]
        public async Task A_report_stays_closed_when_another_way_leads_to_its_unit()
        {
            await GivenAccessRulesAreOn(moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());
            await GivenAUnit(2, 7, new ReportToStore(1, "Not for Ines"));
            const string query = "{ unitByAnotherWay { report(id: 1) { report { name } } } }";

            var reader = await WhenAsked(Alex, query);
            var stranger = await WhenAsked(Ines, query);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader, Does.Contain("Not for Ines").And.Not.Contain("errors"), $"WHAT: Alex, who may read every unit, was answered {reader}. WHY: a report is read through whichever field leads to its unit. HOW: let the report field take level and number from the unit it sits on.");
                Assert.That(stranger, Does.Contain("not-allowed").And.Not.Contain("Not for Ines"), $"WHAT: Ines reached a report of a unit she may not read: {stranger}. WHY: a later field that hands out units must not open their reports. HOW: check the read right on the report field itself.");
            }
        }

        [Test]
        public async Task A_reader_of_a_unit_is_answered_only_with_the_units_own_reports()
        {
            await GivenAccessRulesAreOn();
            await GivenInesMayRead(await GivenAUnit(1, 7, new ReportToStore(1, "Own")));
            await GivenInesMayRead(await GivenAUnit(1, 8, new ReportToStore(2, "Of another unit")));
            await GivenInesMayRead(await GivenAUnit(2, 7, new ReportToStore(3, "Of the same number on another level")));

            var missing = await WhenTheReportIsAsked(Ines, 1, 7, ANumberNothingHas);
            var ofAnotherUnit = await WhenTheReportIsAsked(Ines, 1, 7, 2);
            var ofAnotherLevel = await WhenTheReportIsAsked(Ines, 1, 7, 3);

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(missing, JsonNode.Parse(NotFoundRefusal)!, $"WHAT: a report number nothing has was answered {missing}. WHY: the page says that the report no longer exists. HOW: answer a refusal with the reason NOT_FOUND.");
                AssertSameContent(ofAnotherUnit, JsonNode.Parse(NotFoundRefusal)!, $"WHAT: another unit's report was answered {ofAnotherUnit}. WHY: a report belongs to one unit. HOW: read the report by unit and number together.");
                AssertSameContent(ofAnotherLevel, JsonNode.Parse(NotFoundRefusal)!, $"WHAT: the report of number 7 on level 2 was answered on level 1 as {ofAnotherLevel}. WHY: a number belongs to its level. HOW: read the report by level and number together.");
            }
        }

        [Test]
        public async Task A_report_of_a_type_this_version_does_not_know_is_refused_as_such()
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(1, 7, new ReportToStore(9, "Made by a later version") { Template = "signal" });

            var answer = await WhenTheReportIsAsked(Alex, 1, 7, 9);

            AssertSameContent(answer, JsonNode.Parse(UnsupportedRefusal)!, $"WHAT: a report of an unknown type was answered {answer}. WHY: the page says that a newer version made it. HOW: answer a refusal with the reason TEMPLATE_NOT_SUPPORTED.");
        }

        [Test]
        public async Task A_metric_and_a_reason_this_version_has_no_words_for_are_passed_on_as_they_are()
        {
            // The report rules drop a stored metric they do not know, so only a stand-in can hand one to the schema.
            const string key = "signals-per-week";
            var unknown = new Dictionary<string, CapturedValue> { ["weekly"] = CapturedValue.Absent("paused") };
            var window = new ReportWindow(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), 30);
            var later = new ReportRead(5, "Later", "then-and-now", ReportOwnerKind.Team, 1, 7, new DateOnly(2026, 9, 1))
            {
                ShownMetricKeys = [key],
                ThenAndNow = new ThenAndNowRead(window, window, true, new Dictionary<string, MetricRead> { [key] = new(unknown, unknown) }),
            };
            var reports = new Mock<IReportQueries>();
            reports.Setup(queries => queries.Get(It.IsAny<ReportOwner>(), 5)).Returns(ReportOutcome<ReportRead>.Done(later));
            await GivenAccessRulesAreOn(services => services.AddSingleton(reports.Object));
            await GivenAUnit(1, 7);

            var answer = await WhenTheReportIsAsked(Alex, 1, 7, 5);

            AssertSameContent(answer, AsTheSchemaSaysIt(later), $"WHAT: the report was answered {answer}. WHY: a value a later version stored is shown or kept, never dropped and never a reason to fail. HOW: keep metric keys, number names and reasons as text.");
        }

        [Test]
        public async Task The_reasons_for_refusing_are_those_of_the_application_and_the_list_no_longer_says_what_may_be_created()
        {
            var schema = Utf8GraphQLParser.Parse((await TheSchemaLighthouseBuilds.With()).ToString());
            var reasons = schema.Definitions.OfType<EnumTypeDefinitionNode>()
                .Where(type => type.Name.Value == "ReportRefusalReason")
                .SelectMany(type => type.Values.Select(value => value.Name.Value));
            var listMembers = schema.Definitions.OfType<ObjectTypeDefinitionNode>()
                .Where(type => type.Name.Value == "UnitReports")
                .SelectMany(type => type.Fields.Select(field => field.Name.Value));
            var codes = typeof(ReportRefusalCodes).GetFields()
                .Where(field => field.IsLiteral)
                .Select(field => ((string)field.GetRawConstantValue()!).Replace('-', '_').ToUpper(CultureInfo.InvariantCulture));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reasons, Is.EquivalentTo(codes.Concat(ReasonsBeyondTheRefusalCodes)), "WHAT: the schema's reasons are not one per refusal code plus not found, changed meanwhile, needs Premium and too many. WHY: a code without a member cannot be answered, and the screens word each refusal by its reason. HOW: give the enum a member for each code.");
                Assert.That(listMembers, Is.EqualTo(TheReportsAlone), "WHAT: the list of a unit's reports holds more than the reports. WHY: what may still be created answers another question and has a field of its own on the unit. HOW: move both facts of the limit off the list.");
            }
        }

        [TestCase(false, "", false, TestName = "A free instance with no report of the unit may create one")]
        [TestCase(false, "then-and-now then-and-now", false, TestName = "A free instance holding more reports of one type than the limit may create one of another type")]
        [TestCase(false, "then-and-now metrics", true, TestName = "A free instance holding a report of every type may create none")]
        [TestCase(true, "then-and-now metrics", false, TestName = "A Premium instance may create more than the free limit")]
        public async Task What_may_still_be_created_for_a_unit_follows_the_licence_and_its_reports(bool premium, string stored, bool blocked)
        {
            GivenAccessRulesAreOff(premium);
            await GivenAUnit(1, 7, [.. stored.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select((type, place) => new ReportToStore(place + 1, $"Report {place + 1}") { Template = type })]);

            var answer = await WhenAsked(Nobody, "{ unit(level: 1, number: 7) { reportCreation { blockedByLimit freeLimit } } }");

            var limit = new JsonObject { ["blockedByLimit"] = blocked, ["freeLimit"] = 1 };
            var expected = new JsonObject { ["data"] = new JsonObject { ["unit"] = new JsonObject { ["reportCreation"] = limit } } };
            AssertSameContent(answer, expected, $"WHAT: with the reports [{stored}] and Premium {premium} the answer was {answer}. WHY: the page offers to create a report only where one can be made. HOW: answer the free limit and whether it is used up, as the report rules decide it.");
        }

        private static JsonObject Frozen(string values) => JsonNode.Parse(values)!.AsObject();

        /// <summary>Compares content, not formatting. The expected node is either the whole answer or the report inside it.</summary>
        private static void AssertSameContent(string answer, JsonNode expected, string message)
        {
            var actual = JsonNode.Parse(answer)!;
            if (expected["data"] is null)
            {
                actual = actual["data"]?["unit"]?["report"]?["report"];
                if (actual?["concurrencyToken"] is { } token)
                {
                    actual["concurrencyToken"] = Guid.Parse(token.GetValue<string>()).ToString();
                }
            }

            Assert.That(JsonNode.DeepEquals(actual, expected), Is.True, message);
        }

        private static JsonObject AsTheSchemaSaysIt(ReportRead read) => new JsonObject
        {
            ["id"] = read.Id,
            ["name"] = read.Name,
            ["templateKey"] = read.TemplateKey,
            ["createdOn"] = Day(read.CreatedOn),
            ["concurrencyToken"] = read.ConcurrencyToken.ToString(),
            ["shownMetricKeys"] = new JsonArray([.. read.ShownMetricKeys.Select(key => (JsonNode)key)]),
            ["thenAndNow"] = new JsonObject
            {
                ["thenWindow"] = Window(read.ThenAndNow!.ThenWindow),
                ["nowWindow"] = Window(read.ThenAndNow.NowWindow),
                ["thenRebuildable"] = read.ThenAndNow.ThenRebuildable,
                ["metrics"] = new JsonArray([.. read.ThenAndNow.Metrics.Select(metric => (JsonNode)new JsonObject
                {
                    ["key"] = metric.Key,
                    ["atThen"] = Numbers(metric.Value.AtThen),
                    ["atNow"] = Numbers(metric.Value.AtNow),
                })]),
            },
        };

        private static JsonObject Window(ReportWindow window) => new()
        {
            ["start"] = Day(window.Start),
            ["end"] = Day(window.End),
            ["lengthDays"] = window.LengthDays,
        };

        private static JsonArray Numbers(IReadOnlyDictionary<string, CapturedValue> side)
            => new([.. side.Select(number => (JsonNode)new JsonObject
            {
                ["number"] = number.Key,
                ["value"] = number.Value.Value,
                ["sampleSize"] = number.Value.SampleSize,
                ["absentReason"] = number.Value.AbsentReason,
            })]);

        private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
