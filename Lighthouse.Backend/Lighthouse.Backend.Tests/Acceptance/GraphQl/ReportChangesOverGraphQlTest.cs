using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// Creating, editing and deleting a report over the GraphQL schema, on any level: who may do it, what is stored
    /// afterwards, how each refusal reaches the client, and the choices a new report starts from.
    /// </summary>
    [TestFixture]
    public class ReportChangesOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string TemplatesOfOneUnit =
            "query ReportTemplates($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportTemplates { today earliestStart minimumLengthDays templates { templateKey metrics { key } } } } }";

        private const string CreateOne =
            "mutation CreateReport($unit: UnitKey!, $report: NewReport!) { createReport(unit: $unit, report: $report) { report { id } refusal { reason earliestStart } } }";

        private const string EditOne =
            "mutation EditReport($unit: UnitKey!, $id: Int!, $edit: ReportEdit!) { editReport(unit: $unit, id: $id, edit: $edit) { report { id name templateKey createdOn concurrencyToken shownMetricKeys thenAndNow { thenWindow { start end lengthDays } nowWindow { start end lengthDays } thenRebuildable metrics { key atThen { number value sampleSize absentReason } atNow { number value sampleSize absentReason } } } } refusal { reason earliestStart } } }";

        private const string DeleteOne =
            "mutation DeleteReport($unit: UnitKey!, $id: Int!) { deleteReport(unit: $unit, id: $id) { refusal { reason earliestStart } } }";

        private const int ANumberNothingHas = 987_654;

        private const string StoredToken = "11111111-1111-1111-1111-111111111111";

        private const string AnotherToken = "33333333-3333-3333-3333-333333333333";

        private static readonly string[] Wip = ["wip"];

        [Test]
        public async Task Someone_who_may_change_a_unit_creates_edits_and_deletes_its_report_on_any_level()
        {
            await GivenAccessRulesAreOn();
            foreach (var (level, number) in new[] { (1, 7), (2, 7) })
            {
                var unit = await GivenAUnit(level, number);
                await GivenInesMayChange(unit);

                var created = await WhenCreating(Ines, level, number, ANewReport($"Start of level {level}"));
                var id = JsonNode.Parse(created)?["data"]?["createReport"]?["report"]?["id"]?.GetValue<int>() ?? 0;
                var afterCreating = WhatTheServicePortAnswers(unit, id).Value;

                Assert.That(afterCreating?.Name, Is.EqualTo($"Start of level {level}"), $"WHAT: creating on level {level} was answered {created}. WHY: the report must be there afterwards, and the answer names it. HOW: create through the report commands and answer the new report's id.");

                var edited = await WhenEditing(Ines, level, number, id, AnEdit("Revised", afterCreating!.ConcurrencyToken.ToString()));
                var afterEditing = WhatTheServicePortAnswers(unit, id).Value;

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(afterEditing?.Name, Is.EqualTo("Revised"), $"WHAT: editing on level {level} was answered {edited}. WHY: the change must be stored. HOW: edit through the report commands.");
                    Assert.That(JsonNode.Parse(edited)?["data"]?["editReport"]?["report"]?["name"]?.GetValue<string>(), Is.EqualTo("Revised"), $"WHAT: the answer to the edit was {edited}. WHY: the screen shows the report it is answered with. HOW: answer the report as saved.");
                    Assert.That(JsonNode.Parse(edited)?["data"]?["editReport"]?["report"]?["concurrencyToken"]?.GetValue<string>(), Is.EqualTo(afterEditing?.ConcurrencyToken.ToString()).And.Not.EqualTo(afterCreating.ConcurrencyToken.ToString()), $"WHAT: the answer to the edit was {edited}. WHY: with the token from before the edit, the reader's next edit would be refused as outdated. HOW: answer the token the save gave the report.");
                }

                var deleted = await WhenDeleting(Ines, level, number, id);

                using (Assert.EnterMultipleScope())
                {
                    AssertSameContent(deleted, """{"data":{"deleteReport":{"refusal":null}}}""", $"WHAT: deleting on level {level} was answered {deleted}. WHY: no refusal means it is gone. HOW: answer a payload without a refusal.");
                    Assert.That(WhatTheServicePortAnswers(unit, id).Status, Is.EqualTo(ReportOutcomeStatus.NotFound), $"WHAT: the report of level {level} is still stored. WHY: it was deleted. HOW: delete through the report commands.");
                }
            }
        }

        [TestCase(true, TestName = "Someone who may only read a unit changes none of its reports")]
        [TestCase(false, TestName = "Someone who may not read a unit changes none of its reports")]
        public async Task Without_the_right_to_change_nothing_is_stored_or_removed(bool mayRead)
        {
            await GivenAccessRulesAreOn();
            foreach (var (level, number) in new[] { (1, 7), (2, 7) })
            {
                var unit = await GivenAUnit(level, number, AStoredReport(level, "Keep me"));
                if (mayRead)
                {
                    await GivenInesMayRead(unit);
                }

                var create = await WhenCreating(Ines, level, number, ANewReport("Not allowed"));
                var createOnNothing = await WhenCreating(Ines, level, ANumberNothingHas, ANewReport("Not allowed"));
                var edit = await WhenEditing(Ines, level, number, level, AnEdit("Changed", StoredToken));
                var editOfNothing = await WhenEditing(Ines, level, number, ANumberNothingHas, AnEdit("Changed", StoredToken));
                var editOnNothing = await WhenEditing(Ines, level, ANumberNothingHas, level, AnEdit("Changed", StoredToken));
                var delete = await WhenDeleting(Ines, level, number, level);
                var deleteOfNothing = await WhenDeleting(Ines, level, number, ANumberNothingHas);
                var deleteOnNothing = await WhenDeleting(Ines, level, ANumberNothingHas, level);

                var stored = await StoredOn(unit);

                using (Assert.EnterMultipleScope())
                {
                    foreach (var answer in new[] { create, edit, delete })
                    {
                        Assert.That(answer, Does.Contain("\"code\":\"not-allowed\""), $"WHAT: on level {level} the change was answered {answer}. WHY: changing a report needs the right to change the unit. HOW: check the write right of the level before the change runs.");
                    }

                    Assert.That(new[] { createOnNothing, editOfNothing, editOnNothing, deleteOfNothing, deleteOnNothing }, Is.EqualTo(new[] { create, edit, edit, delete, delete }), "WHAT: a missing unit or report is refused with another answer than a stored one. WHY: the difference tells somebody without the right what exists. HOW: refuse before looking anything up.");
                    Assert.That(stored, Is.EqualTo(Listed(unit, "Keep me")), $"WHAT: the reports of level {level} changed. WHY: a refused change stores and removes nothing. HOW: check the right before writing.");
                }
            }
        }

        [Test]
        public async Task With_the_right_a_unit_that_does_not_exist_is_not_found()
        {
            await GivenAccessRulesAreOn();

            var answers = new[]
            {
                await WhenCreating(Alex, 1, ANumberNothingHas, ANewReport("Nowhere")),
                await WhenEditing(Alex, 2, ANumberNothingHas, 1, AnEdit("Nowhere", StoredToken)),
                await WhenDeleting(Alex, 1, ANumberNothingHas, 1),
            };

            using (Assert.EnterMultipleScope())
            {
                foreach (var answer in answers)
                {
                    Assert.That(answer, Does.Contain("\"code\":\"not-found\""), $"WHAT: a change on a unit that does not exist was answered {answer}. WHY: it is not a refusal about a report. HOW: answer the error not-found.");
                }
            }
        }

        [Test]
        public async Task A_report_the_unit_does_not_hold_is_neither_edited_nor_deleted()
        {
            await GivenAccessRulesAreOn();
            var own = await GivenAUnit(1, 7);
            var other = await GivenAUnit(1, 8, AStoredReport(2, "Of another unit"));
            var sameNumber = await GivenAUnit(2, 7, AStoredReport(3, "Of the same number on another level"));

            foreach (var id in new[] { ANumberNothingHas, 2, 3 })
            {
                var edit = await WhenEditing(Alex, own.Level.ToNumber(), own.Number, id, AnEdit("Taken over", StoredToken));
                var delete = await WhenDeleting(Alex, own.Level.ToNumber(), own.Number, id);

                using (Assert.EnterMultipleScope())
                {
                    AssertSameContent(edit, """{"data":{"editReport":{"report":null,"refusal":{"reason":"NOT_FOUND","earliestStart":null}}}}""", $"WHAT: editing report {id} was answered {edit}. WHY: the screen says it no longer exists. HOW: answer the refusal NOT_FOUND.");
                    AssertSameContent(delete, """{"data":{"deleteReport":{"refusal":{"reason":"NOT_FOUND","earliestStart":null}}}}""", $"WHAT: deleting report {id} was answered {delete}. WHY: the dialog counts it as already gone. HOW: answer the refusal NOT_FOUND.");
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await StoredOn(other), Is.EqualTo(Listed(other, "Of another unit")), "WHAT: another unit's report changed. WHY: a report belongs to one unit. HOW: find it by unit and number together.");
                Assert.That(await StoredOn(sameNumber), Is.EqualTo(Listed(sameNumber, "Of the same number on another level")), "WHAT: the report of the same unit number on another level changed. WHY: a number belongs to its level. HOW: find it by level and number together.");
            }
        }

        [TestCase("then-and-now", 0, "NAME_MISSING", TestName = "A new report without a name is refused as such")]
        [TestCase("then-and-now", Report.LongestName + 1, "NAME_TOO_LONG", TestName = "A new report with too long a name is refused as such")]
        [TestCase("signal", 5, "TEMPLATE_NOT_SUPPORTED", TestName = "A new report of a type this version does not know is refused as such")]
        public async Task A_refused_creation_names_its_reason_and_stores_nothing(string templateKey, int nameLength, string reason)
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7);
            var report = ANewReport(new string('n', nameLength));
            report["templateKey"] = templateKey;

            var answer = await WhenCreating(Alex, 1, 7, report);

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(answer, Refused("createReport", reason), $"WHAT: the creation was answered {answer}. WHY: the wizard words the refusal by its reason. HOW: answer the refusal of the report commands.");
                Assert.That(await StoredOn(unit), Is.EqualTo(Listed(unit)), "WHAT: a refused report was stored. WHY: a refusal changes nothing. HOW: create only through the report commands.");
            }
        }

        [Test]
        public async Task A_refused_edit_names_its_reason_and_keeps_the_stored_report()
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7, AStoredReport(1, "Keep me"));

            var answer = await WhenEditing(Alex, 1, 7, 1, AnEdit(" ", StoredToken));

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(answer, Refused("editReport", "NAME_MISSING"), $"WHAT: the edit was answered {answer}. WHY: the wizard words the refusal by its reason. HOW: answer the refusal of the report commands.");
                Assert.That(await StoredOn(unit), Is.EqualTo(Listed(unit, "Keep me")), "WHAT: a refused edit changed the report. WHY: a refusal changes nothing. HOW: edit only through the report commands.");
            }
        }

        [Test]
        public async Task An_edit_made_on_an_outdated_report_is_refused_and_loses_nothing()
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7, AStoredReport(1, "Theirs"));

            var answer = await WhenEditing(Alex, 1, 7, 1, AnEdit("Mine", AnotherToken));

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(answer, Refused("editReport", "CHANGED_MEANWHILE"), $"WHAT: an outdated edit was answered {answer}. WHY: the wizard says that someone else changed the report. HOW: catch the failed save in the mutation and answer CHANGED_MEANWHILE.");
                var stored = WhatTheServicePortAnswers(unit, 1).Value!;
                Assert.That((stored.Name, stored.ConcurrencyToken.ToString()), Is.EqualTo(("Theirs", StoredToken)), "WHAT: the outdated edit overwrote the report. WHY: the other person's change must stay. HOW: send the token the edit was made on.");
            }
        }

        [Test]
        public async Task A_report_changed_while_it_is_deleted_is_refused_as_changed_meanwhile()
        {
            var commands = new Mock<IReportCommands>();
            commands.Setup(port => port.Delete(It.IsAny<ReportOwner>(), 1)).ThrowsAsync(new DbUpdateConcurrencyException());
            await GivenAccessRulesAreOn(services => services.AddSingleton(commands.Object));
            await GivenAUnit(1, 7);

            var answer = await WhenDeleting(Alex, 1, 7, 1);

            AssertSameContent(answer, """{"data":{"deleteReport":{"refusal":{"reason":"CHANGED_MEANWHILE","earliestStart":null}}}}""", $"WHAT: the delete was answered {answer}. WHY: it lost against another change, which is expected and not a failure of the server. HOW: catch the failed save in the mutation.");
        }

        [Test]
        public async Task The_free_version_refuses_the_second_report_of_a_unit()
        {
            GivenAccessRulesAreOffAndNoPremiumLicence();
            var unit = await GivenAUnit(2, 7);

            var first = await WhenCreating(Nobody, 2, 7, ANewReport("The free one"));
            var second = await WhenCreating(Nobody, 2, 7, ANewReport("One too many"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first, Does.Contain("\"refusal\":null"), $"WHAT: the first report was answered {first}. WHY: the free version creates one. HOW: create through the report commands.");
                AssertSameContent(second, Refused("createReport", "REPORT_CAP_REACHED"), $"WHAT: the second report was answered {second}. WHY: the page says that the limit is used up. HOW: answer the refusal of the report commands.");
                Assert.That(await StoredOn(unit), Is.EqualTo(Listed(unit, "The free one")), "WHAT: the unit holds another report than the first. WHY: the limit holds over this address too. HOW: create only through the report commands.");
            }
        }

        [Test]
        public async Task A_then_and_now_report_without_its_windows_is_a_mistake_of_the_caller()
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7);
            var report = ANewReport("No windows");
            report.Remove("thenAndNow");

            var answer = await WhenCreating(Alex, 1, 7, report);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Does.Contain("\"code\":\"invalid-request\"").And.Contain(NewReportRequest.ThenAndNowIncomplete), $"WHAT: the request was answered {answer}. WHY: the app never sends it, so it is no refusal a screen words. HOW: answer the error invalid-request with the text REST uses.");
                Assert.That(await StoredOn(unit), Is.EqualTo(Listed(unit)), "WHAT: a report without windows was stored. WHY: it could not be shown. HOW: refuse before creating.");
            }
        }

        [Test]
        public async Task A_reader_of_a_unit_gets_the_choices_a_new_report_starts_from_and_nobody_else_does()
        {
            var ofALeafUnit = new ReportTemplatesRead(new DateOnly(2026, 10, 2), null, 14, [new ReportTemplateRead("then-and-now", [new ReportTemplateMetricRead("wip")])]);
            var ofAnUpperUnit = new ReportTemplatesRead(new DateOnly(2026, 10, 2), new DateOnly(2026, 7, 4), 21, [new ReportTemplateRead("signal", [new ReportTemplateMetricRead("signals-per-week"), new ReportTemplateMetricRead("arrivals")])]);
            var queries = new Mock<IReportQueries>();
            queries.Setup(port => port.OfferedSections(It.IsAny<string>())).Returns([]);
            queries.Setup(port => port.Templates(new ReportOwner(new UnitId(LevelId.FromNumber(1), 7)))).Returns(ReportOutcome<ReportTemplatesRead>.Done(ofALeafUnit));
            queries.Setup(port => port.Templates(new ReportOwner(new UnitId(LevelId.FromNumber(3), 12)))).Returns(ReportOutcome<ReportTemplatesRead>.Done(ofAnUpperUnit));
            queries.Setup(port => port.Templates(new ReportOwner(new UnitId(LevelId.FromNumber(2), ANumberNothingHas)))).Returns(ReportOutcome<ReportTemplatesRead>.NotFound());
            await GivenAccessRulesAreOn(services => services.AddSingleton(queries.Object));
            await GivenInesMayRead(await GivenAUnit(1, 7));
            await GivenInesMayRead(await GivenAUnit(3, 12));
            await GivenAUnit(2, 7);

            var leaf = await WhenTheTemplatesAreAsked(Ines, 1, 7);
            var upper = await WhenTheTemplatesAreAsked(Ines, 3, 12);
            var closed = await WhenTheTemplatesAreAsked(Ines, 2, 7);
            var nothingThere = await WhenTheTemplatesAreAsked(Ines, 2, ANumberNothingHas);
            var missing = await WhenTheTemplatesAreAsked(Alex, 2, ANumberNothingHas);

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(leaf, AsTheSchemaSaysIt(ofALeafUnit), $"WHAT: the choices of a unit of the lowest level were answered {leaf}. WHY: the wizard offers these types and metrics. HOW: answer what the report queries give for the unit, with no earliest start where all history is kept.");
                AssertSameContent(upper, AsTheSchemaSaysIt(ofAnUpperUnit), $"WHAT: the choices of an upper unit were answered {upper}. WHY: every window is held to these days, and a later type or metric is passed on. HOW: answer what the report queries give for that unit, keys as text.");
                Assert.That(closed, Does.Contain("\"code\":\"not-allowed\""), $"WHAT: Ines, who may not read level 2 number 7, was answered {closed}. WHY: the choices say how much history a unit keeps. HOW: require the read right.");
                Assert.That(nothingThere, Is.EqualTo(closed), "WHAT: a missing unit is refused with another answer than a stored one. WHY: the difference tells which units exist. HOW: refuse before looking the unit up.");
                Assert.That(missing, Does.Contain("\"code\":\"not-found\""), $"WHAT: the choices of a unit that does not exist were answered {missing}. WHY: the unit is gone. HOW: answer the error not-found.");
            }
        }

        [Test]
        public async Task The_answers_the_frontend_is_tested_with_are_the_answers_the_server_gives()
        {
            await GivenAccessRulesAreOn();
            await GivenAUnit(3, 12, AStoredReport(4, "Engagement start") with
            {
                ShownMetricKeys = ["cycle-time", "throughput"],
                Captures = new Dictionary<string, JsonObject>
                {
                    ["cycle-time"] = Frozen("""{"p85":{"value":21,"sampleSize":38},"p50":{"absentReason":"no-finished-items"}}"""),
                    ["throughput"] = Frozen("""{"total":{"value":45,"sampleSize":30},"perDay":{"value":1.5,"sampleSize":30}}"""),
                },
            });
            var sample = JsonNode.Parse(TheSample("report-changes-answers.json"))!;
            var reaching = ANewReport("Too far back");
            reaching["thenAndNow"] = ThenOf("2025-10-10");

            var templates = await WhenTheTemplatesAreAsked(Alex, 3, 12);
            var refused = await WhenCreating(Alex, 3, 12, reaching);
            var created = await WhenCreating(Alex, 3, 12, ANewReport("A second look"));
            var editOfTheStored = AnEdit("Engagement start, revised", StoredToken);
            editOfTheStored["shownMetricKeys"] = new List<string> { "throughput" };
            var edited = await WhenEditing(Alex, 3, 12, 4, editOfTheStored);
            var deleted = await WhenDeleting(Alex, 3, 12, 4);

            var editedContent = JsonNode.Parse(edited)!;
            if (editedContent["data"]?["editReport"]?["report"] is { } report)
            {
                report["concurrencyToken"] = sample["edited"]!["data"]!["editReport"]!["report"]!["concurrencyToken"]!.GetValue<string>();
            }

            using (Assert.EnterMultipleScope())
            {
                AssertSameContent(templates, sample["templates"]!.ToJsonString(), $"WHAT: the choices were answered {templates}. WHY: the frontend's tests read the sample. HOW: give its content, or change it together with the frontend.");
                AssertSameContent(refused, sample["refused"]!.ToJsonString(), $"WHAT: a Then before the kept history was answered {refused}. WHY: the wizard names the earliest possible day. HOW: answer the reason and that day.");
                AssertSameContent(created, sample["created"]!.ToJsonString(), $"WHAT: the creation was answered {created}. WHY: the frontend's tests read the sample. HOW: answer the new report's id.");
                AssertSameContent(editedContent.ToJsonString(), sample["edited"]!.ToJsonString(), $"WHAT: the edit was answered {edited}. WHY: the screen shows the report it is answered with. HOW: answer the whole report as saved.");
                AssertSameContent(deleted, sample["deleted"]!.ToJsonString(), $"WHAT: the delete was answered {deleted}. WHY: the frontend's tests read the sample. HOW: answer a payload without a refusal.");
            }
        }

        /// <summary>It captured the metric the edits show, so an edit of it is refused only for what the scenario does.</summary>
        private static ReportToStore AStoredReport(int id, string name) => new(id, name)
        {
            ConcurrencyToken = Guid.Parse(StoredToken),
            Captures = new Dictionary<string, JsonObject> { ["wip"] = Frozen("""{"average":{"value":7,"sampleSize":30}}""") },
        };

        private static Dictionary<string, object?> ThenOf(string endsOn)
            => new() { ["thenEndDate"] = endsOn, ["thenLengthDays"] = 30 };

        private static Dictionary<string, object?> ANewReport(string name) => new()
        {
            ["templateKey"] = "then-and-now",
            ["name"] = name,
            ["shownMetricKeys"] = Wip,
            ["thenAndNow"] = ThenOf("2026-07-31"),
        };

        private static Dictionary<string, object?> AnEdit(string name, string token) => new()
        {
            ["name"] = name,
            ["shownMetricKeys"] = Wip,
            ["concurrencyToken"] = token,
        };

        private static Dictionary<string, object?> Unit(int level, int number) => new() { ["level"] = level, ["number"] = number };

        private Task<string> WhenCreating(ClaimsPrincipal who, int level, int number, Dictionary<string, object?> report)
            => WhenAsked(who, CreateOne, new Dictionary<string, object?> { ["unit"] = Unit(level, number), ["report"] = report });

        private Task<string> WhenEditing(ClaimsPrincipal who, int level, int number, int id, Dictionary<string, object?> edit)
            => WhenAsked(who, EditOne, new Dictionary<string, object?> { ["unit"] = Unit(level, number), ["id"] = id, ["edit"] = edit });

        private Task<string> WhenDeleting(ClaimsPrincipal who, int level, int number, int id)
            => WhenAsked(who, DeleteOne, new Dictionary<string, object?> { ["unit"] = Unit(level, number), ["id"] = id });

        private Task<string> WhenTheTemplatesAreAsked(ClaimsPrincipal who, int level, int number)
            => WhenAsked(who, TemplatesOfOneUnit, Unit(level, number));

        private async Task<string> StoredOn(UnitId unit)
            => WhatItSays(await WhenTheReportsAreAsked(Alex, unit.Level.ToNumber(), unit.Number));

        private static string Listed(UnitId unit, params string[] names)
            => $"level {unit.Level.ToNumber()} number {unit.Number}: [{string.Join(", ", names)}]";

        private static JsonObject Frozen(string values) => JsonNode.Parse(values)!.AsObject();

        private static string Refused(string mutation, string reason)
            => new JsonObject { ["data"] = new JsonObject { [mutation] = new JsonObject { ["report"] = null, ["refusal"] = new JsonObject { ["reason"] = reason, ["earliestStart"] = null } } } }.ToJsonString();

        private static void AssertSameContent(string answer, string expected, string message)
            => Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), JsonNode.Parse(expected)), Is.True, message);

        private static string AsTheSchemaSaysIt(ReportTemplatesRead read)
        {
            var choices = new JsonObject
            {
                ["today"] = read.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["earliestStart"] = read.EarliestStart?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["minimumLengthDays"] = read.MinimumLengthDays,
                ["templates"] = new JsonArray([.. read.Templates.Select(template => (JsonNode)new JsonObject
                {
                    ["templateKey"] = template.TemplateKey,
                    ["metrics"] = new JsonArray([.. template.Metrics.Select(metric => (JsonNode)new JsonObject { ["key"] = metric.Key })]),
                })]),
            };
            return new JsonObject { ["data"] = new JsonObject { ["unit"] = new JsonObject { ["reportTemplates"] = choices } } }.ToJsonString();
        }
    }
}
