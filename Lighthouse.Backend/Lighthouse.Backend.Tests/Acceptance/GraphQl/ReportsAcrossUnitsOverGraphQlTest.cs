using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.API.Swagger;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// The page of all reports over the GraphQL schema: it names and offers only units the caller may read, a run over
    /// several units or reports answers each one by itself, a refused run changes nothing, and the published REST
    /// description marks every address of reports as deprecated.
    /// </summary>
    [TestFixture]
    public class ReportsAcrossUnitsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string ThePage =
            "{ reports { name level number unitName } reportCreationOptions { units { level number name } } }";

        private const string AllReports =
            "query AllReports { reports { id name templateKey createdOn thenRebuildable level number unitName } }";

        private const string Options =
            "query ReportCreationOptions { reportCreationOptions { today minimumLengthDays templates { templateKey metricKeys { leaf upper } charts { leaf { key settings columns } upper { key settings columns } } } units { level number name earliestStart } } }";

        private const string CreateSeveral =
            "mutation CreateReports($units: [UnitKey!]!, $report: NewReport!) { createReports(units: $units, report: $report) { outcomes { level number unitName reportId refusal { reason earliestStart } } refusal { reason earliestStart } } }";

        private const string DeleteSeveral =
            "mutation DeleteReports($ids: [Int!]!) { deleteReports(ids: $ids) { outcomes { reportId removed reason } refusal { reason earliestStart } } }";

        private const int ANumberNothingHas = 999;

        private const string UnitsNamedWrongly = "A run names at least one owner, and every owner needs a known kind and its id.";

        [Test]
        public async Task The_page_names_and_offers_only_the_units_each_person_may_read()
        {
            await GivenAccessRulesAreOn();
            var leaf = await GivenAUnit(1, 7, new ReportToStore(1, "Of the leaf unit"));
            await GivenAUnit(2, 7, new ReportToStore(2, "Of the second level"));
            var top = await GivenAUnit(3, 8, new ReportToStore(3, "Of the third level"));

            var withoutAnyRight = await WhenAsked(Ines, ThePage);
            await GivenInesMayRead(leaf);
            await GivenInesMayRead(top);
            var viewer = await WhenAsked(Ines, ThePage);
            var admin = await WhenAsked(Alex, ThePage);

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(withoutAnyRight, ThePageShowing(), $"WHAT: somebody without any right was answered {withoutAnyRight}. WHY: nobody learns of a unit they may not read, and an empty page is no failure. HOW: answer two empty lists.");
                AssertSameContent(viewer, ThePageShowing((1, 7, "Of the leaf unit"), (3, 8, "Of the third level")), $"WHAT: a viewer of two units was answered {viewer}. WHY: the page names and offers exactly the units the person may read, on the level asked, also where another level has the same number. HOW: give the readable units to the list and to the choices, and say who asks on both fields.");
                AssertSameContent(admin, ThePageShowing((1, 7, "Of the leaf unit"), (2, 7, "Of the second level"), (3, 8, "Of the third level")), $"WHAT: an admin was answered {admin}. WHY: an admin reads every unit. HOW: ask the access service which units are readable.");
            }
        }

        [Test]
        public async Task The_page_and_its_runs_are_the_sample_answers_the_frontend_is_tested_with()
        {
            await GivenAccessRulesAreOn();
            await GivenInesMayChange(await GivenAUnit(1, 7, new ReportToStore(4, "Engagement start")));
            await GivenAUnit(3, 12, new ReportToStore(5, "Made by a later version") { Template = "signal" });
            var sample = JsonNode.Parse(TheSample("reports-across-units-answers.json"))!;

            var list = await WhenAsked(Alex, AllReports);
            var options = await WhenAsked(Alex, Options);
            var created = await WhenCreating(Ines, ANewReport(), (3, 12), (1, 7));
            var outsideHistory = await WhenCreating(Alex, ANewReport(thenEndsOn: "2025-10-10"), (1, 7));
            var tooManyUnits = await WhenCreating(Alex, ANewReport(), LeafUnits(51));
            var removed = await WhenDeleting(Ines, 5, 4, ANumberNothingHas);
            var tooManyReports = await WhenDeleting(Alex, [.. Enumerable.Range(1, 51)]);

            (string Name, string Answer)[] answers =
            [
                ("list", list),
                ("options", options),
                ("created", WithTheReportIdOfTheSample(created, sample["created"]!)),
                ("outsideHistory", outsideHistory),
                ("tooManyUnits", tooManyUnits),
                ("removed", removed),
                ("tooManyReports", tooManyReports),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, answer) in answers)
                {
                    AssertSameContent(answer, sample[name]!.ToJsonString(), $"WHAT: the answer '{name}' was {answer}. WHY: the frontend's tests read the sample, and prove nothing about an answer the server does not give. HOW: give its content, or change the sample together with the frontend.");
                }
            }
        }

        [Test]
        public async Task A_run_answers_each_unit_once_in_the_order_asked_and_creates_only_where_it_may()
        {
            await GivenAccessRulesAreOn();
            var mayChange = await GivenAUnit(1, 7);
            var mayOnlyRead = await GivenAUnit(2, 7);
            await GivenInesMayChange(mayChange);
            await GivenInesMayRead(mayOnlyRead);

            var mixed = await WhenCreating(Ines, ANewReport(), (2, 7), (1, 7), (1, 7), (1, ANumberNothingHas));
            var missing = await WhenCreating(Alex, ANewReport(), (1, ANumberNothingHas));
            var idsAnswered = OutcomesOf(mixed, "createReports").Select(outcome => outcome["reportId"]?.GetValue<int>()).Where(id => id is not null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatEachUnitGot(mixed), Is.EqualTo($"2/7 NOT_ADMIN, 1/7 created, 1/{ANumberNothingHas} NOT_ADMIN"), $"WHAT: the run was answered {mixed}. WHY: each unit is answered once, in the order first named, and without the right a missing unit reads as any other. HOW: hand the distinct units and the caller's right to the bulk commands.");
                Assert.That(WhatEachUnitGot(missing), Is.EqualTo($"1/{ANumberNothingHas} OWNER_NOT_FOUND"), $"WHAT: a unit that does not exist was answered {missing}. WHY: who has the right is told that it is gone. HOW: answer the refusal of the bulk commands.");
                Assert.That(idsAnswered, Is.EqualTo(await IdsStoredOn(mayChange)), $"WHAT: the run was answered {mixed}, with other ids than the unit's reports have. WHY: the page opens and marks the new report by this id. HOW: answer the id the bulk commands give.");
                Assert.That((await ReportsStoredOn(mayChange), await ReportsStoredOn(mayOnlyRead)), Is.EqualTo((1, 0)), "WHAT: the units hold other numbers of reports than one and none. WHY: a unit named twice gets one report, and a unit the person may not change gets none. HOW: create only through the bulk commands.");
            }
        }

        [Test]
        public async Task A_removal_answers_each_report_once_and_keeps_what_may_not_be_removed()
        {
            await GivenAccessRulesAreOn();
            var mayChange = await GivenAUnit(1, 7, new ReportToStore(1, "Goes"));
            var mayOnlyRead = await GivenAUnit(2, 7, new ReportToStore(2, "Stays"));
            await GivenInesMayChange(mayChange);
            await GivenInesMayRead(mayOnlyRead);

            var answer = await WhenDeleting(Ines, 2, 1, 1);

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(answer, """{"data":{"deleteReports":{"outcomes":[{"reportId":2,"removed":false,"reason":"NOT_ADMIN"},{"reportId":1,"removed":true,"reason":null}],"refusal":null}}}""", $"WHAT: the removal was answered {answer}. WHY: each report is answered once, and one refusal does not hide the other. HOW: hand the ids and the caller's right to the bulk remover.");
                Assert.That((await ReportsStoredOn(mayChange), await ReportsStoredOn(mayOnlyRead)), Is.EqualTo((0, 1)), "WHAT: the wrong reports are stored afterwards. WHY: only what the person may change is removed. HOW: remove only through the bulk remover.");
            }
        }

        [Test]
        public async Task The_free_version_is_refused_a_run_before_anything_else_is_judged_and_may_still_remove()
        {
            GivenAccessRulesAreOffAndNoPremiumLicence();
            var unit = await GivenAUnit(1, 7, new ReportToStore(1, "First"), new ReportToStore(2, "Second"));

            var one = await WhenCreating(Nobody, ANewReport(), (1, 7));
            var tooMany = await WhenCreating(Nobody, ANewReport(), LeafUnits(51));
            var none = await WhenCreating(Nobody, ANewReport());
            var storedAfterCreating = await ReportsStoredOn(unit);
            var removal = await WhenDeleting(Nobody, 1, 2);
            var storedAfterRemoving = await ReportsStoredOn(unit);

            using (Assert.EnterMultipleScope())
            {
                foreach (var answer in new[] { one, tooMany, none })
                {
                    AssertSameContent(answer, """{"data":{"createReports":{"outcomes":[],"refusal":{"reason":"NEEDS_PREMIUM","earliestStart":null}}}}""", $"WHAT: the free version's run was answered {answer}. WHY: creating many needs Premium, whatever else is wrong with the run. HOW: ask the licence first.");
                }

                Assert.That(storedAfterCreating, Is.EqualTo(2), "WHAT: a refused run stored or removed a report. WHY: a refusal of the whole run changes nothing. HOW: refuse before creating.");
                Assert.That(storedAfterRemoving, Is.Zero, $"WHAT: the free version's removal was answered {removal}. WHY: removing many never needed Premium. HOW: ask the licence for creating only.");
            }
        }

        [Test]
        public async Task A_run_holds_fifty_units_each_counted_once_and_a_longer_one_changes_nothing()
        {
            GivenAccessRulesAreOff(premium: true);
            var unit = await GivenAUnit(1, 1);

            var tooMany = await WhenCreating(Nobody, ANewReport(), LeafUnits(51));
            var storedAfterRefusal = await ReportsStoredOn(unit);
            var full = await WhenCreating(Nobody, ANewReport(), [.. LeafUnits(50), (1, 1)]);
            var storedAfterFullRun = await ReportsStoredOn(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tooMany, Does.Contain("TOO_MANY"), $"WHAT: a run over 51 units was answered {tooMany}. WHY: one run holds no more than 50. HOW: refuse the whole run.");
                Assert.That(storedAfterRefusal, Is.Zero, "WHAT: a refused run stored a report. WHY: a refusal of the whole run changes nothing. HOW: count before creating.");
                Assert.That(OutcomesOf(full, "createReports"), Has.Count.EqualTo(50), $"WHAT: a run over 50 units, one named twice, was answered {full}. WHY: the most counts each unit once. HOW: count the distinct units.");
                Assert.That(storedAfterFullRun, Is.EqualTo(1), "WHAT: the unit named twice does not hold one report. WHY: it is one unit. HOW: hand each unit over once.");
            }
        }

        [Test]
        public async Task A_removal_holds_fifty_ids_as_sent_and_a_longer_one_removes_nothing()
        {
            GivenAccessRulesAreOff(premium: true);
            var unit = await GivenAUnit(1, 1, new ReportToStore(1, "Named twice"));

            var tooMany = await WhenDeleting(Nobody, [.. Enumerable.Range(1, 50), 1]);
            var storedAfterRefusal = await ReportsStoredOn(unit);
            var full = await WhenDeleting(Nobody, [.. Enumerable.Range(1, 50)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tooMany, Does.Contain("TOO_MANY"), $"WHAT: a removal of 51 ids, one of them twice, was answered {tooMany}. WHY: a removal counts the ids sent. HOW: count before leaving out repeats.");
                Assert.That(storedAfterRefusal, Is.EqualTo(1), "WHAT: a refused removal removed a report. WHY: a refusal of the whole run changes nothing. HOW: count before removing.");
                Assert.That(OutcomesOf(full, "deleteReports"), Has.Count.EqualTo(50), $"WHAT: a removal of 50 ids was answered {full}. WHY: 50 is the most, not one too many. HOW: refuse only above it.");
            }
        }

        [Test]
        public async Task A_run_the_app_never_sends_is_a_mistake_of_the_caller()
        {
            GivenAccessRulesAreOff(premium: true);
            var unit = await GivenAUnit(1, 7);
            var withoutWindows = ANewReport();
            withoutWindows.Remove("thenAndNow");

            (string Sent, string Answer, string Message)[] mistakes =
            [
                ("no unit", await WhenCreating(Nobody, ANewReport()), UnitsNamedWrongly),
                ("level 0", await WhenCreating(Nobody, ANewReport(), (0, 7), (1, 7)), UnitsNamedWrongly),
                ("51 units and no windows", await WhenCreating(Nobody, withoutWindows, LeafUnits(51)), "A report needs the day Then ends and how many days it spans."),
                ("no report to remove", await WhenDeleting(Nobody), "A removal names at least one report."),
            ];

            var stored = await ReportsStoredOn(unit);

            using (Assert.EnterMultipleScope())
            {
                foreach (var (sent, answer, message) in mistakes)
                {
                    var error = JsonNode.Parse(answer)?["errors"]?[0];
                    Assert.That((error?["extensions"]?["code"]?.GetValue<string>(), error?["message"]?.GetValue<string>()), Is.EqualTo(("invalid-request", message)), $"WHAT: a run with {sent} was answered {answer}. WHY: it is a mistake of a caller, told with the text the REST address uses, and judged before the run is counted. HOW: answer the error invalid-request.");
                }

                Assert.That(stored, Is.Zero, "WHAT: a mistaken run stored a report. WHY: the run is refused whole. HOW: judge the request before creating.");
            }
        }

        [Test]
        public void Every_REST_address_of_reports_is_marked_deprecated()
        {
            var paths = JsonNode.Parse(File.ReadAllText(OpenApiDocumentWriter.CommittedDocumentPath()))!["paths"]!.AsObject();
            var ofReports = paths.Where(path => path.Key.Contains("/reports", StringComparison.Ordinal)).ToList();
            var notDeprecated = ofReports
                .SelectMany(path => path.Value!.AsObject().Select(operation => (Path: path.Key, Verb: operation.Key, Marked: operation.Value?["deprecated"]?.GetValue<bool>() == true)))
                .Where(operation => !operation.Marked)
                .Select(operation => $"{operation.Verb.ToUpperInvariant()} {operation.Path}")
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ofReports, Has.Count.EqualTo(19), "WHAT: the description does not list the 19 report addresses. WHY: they all keep answering. HOW: keep every one of them in the description.");
                Assert.That(notDeprecated, Is.Empty, "WHAT: these operations are not marked deprecated. WHY: a client learns from the description to move to GraphQL. HOW: mark the actions of the report controllers and write the description again.");
            }
        }

        private static (int Level, int Number)[] LeafUnits(int count)
            => [.. Enumerable.Range(1, count).Select(number => (1, number))];

        private static Dictionary<string, object?> ANewReport(string thenEndsOn = "2026-07-31") => new()
        {
            ["templateKey"] = "then-and-now",
            ["name"] = "Engagement start",
            ["shownMetricKeys"] = new[] { "wip" },
            ["thenAndNow"] = new Dictionary<string, object?> { ["thenEndDate"] = thenEndsOn, ["thenLengthDays"] = 30 },
        };

        private Task<string> WhenCreating(ClaimsPrincipal who, Dictionary<string, object?> report, params (int Level, int Number)[] units)
            => WhenAsked(who, CreateSeveral, new Dictionary<string, object?>
            {
                ["units"] = units.Select(unit => new Dictionary<string, object?> { ["level"] = unit.Level, ["number"] = unit.Number }).ToList(),
                ["report"] = report,
            });

        private Task<string> WhenDeleting(ClaimsPrincipal who, params int[] ids)
            => WhenAsked(who, DeleteSeveral, new Dictionary<string, object?> { ["ids"] = ids.ToList() });

        private async Task<int> ReportsStoredOn(UnitId unit) => (await IdsStoredOn(unit)).Count;

        private async Task<IReadOnlyList<int>> IdsStoredOn(UnitId unit)
        {
            var answer = await WhenTheReportsAreAsked(Alex, unit.Level.ToNumber(), unit.Number);
            return [.. JsonNode.Parse(answer)!["data"]!["unit"]!["reports"]!["reports"]!.AsArray().Select(report => report!["id"]!.GetValue<int>())];
        }

        private static string ThePageShowing(params (int Level, int Number, string Report)[] shown)
            => new JsonObject
            {
                ["data"] = new JsonObject
                {
                    ["reports"] = new JsonArray([.. shown.Select(unit => (JsonNode)new JsonObject { ["name"] = unit.Report, ["level"] = unit.Level, ["number"] = unit.Number, ["unitName"] = $"Checkout {unit.Level}-{unit.Number}" })]),
                    ["reportCreationOptions"] = new JsonObject
                    {
                        ["units"] = new JsonArray([.. shown.Select(unit => (JsonNode)new JsonObject { ["level"] = unit.Level, ["number"] = unit.Number, ["name"] = $"Checkout {unit.Level}-{unit.Number}" })]),
                    },
                },
            }.ToJsonString();

        /// <summary>The store gives a new report its id, so any id it gave is read as the sample's.</summary>
        private static string WithTheReportIdOfTheSample(string answer, JsonNode sample)
        {
            var content = JsonNode.Parse(answer)!;
            if (content["data"]?["createReports"]?["outcomes"] is JsonArray { Count: 2 } outcomes && outcomes[1]!["reportId"]?.GetValue<int>() > 0)
            {
                outcomes[1]!["reportId"] = sample["data"]!["createReports"]!["outcomes"]![1]!["reportId"]!.GetValue<int>();
            }

            return content.ToJsonString();
        }

        /// <summary>The outcomes of a run, or none when the answer holds no run.</summary>
        private static IReadOnlyList<JsonNode> OutcomesOf(string answer, string run)
            => JsonNode.Parse(answer)?["data"]?[run]?["outcomes"] is JsonArray outcomes ? [.. outcomes.Select(outcome => outcome!)] : [];

        private static string WhatEachUnitGot(string answer)
            => string.Join(", ", OutcomesOf(answer, "createReports").Select(outcome =>
                $"{outcome["level"]}/{outcome["number"]} {outcome["refusal"]?["reason"]?.GetValue<string>() ?? "created"}"));

        private static void AssertSameContent(string answer, string expected, string message)
            => Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), JsonNode.Parse(expected)), Is.True, message);
    }
}
