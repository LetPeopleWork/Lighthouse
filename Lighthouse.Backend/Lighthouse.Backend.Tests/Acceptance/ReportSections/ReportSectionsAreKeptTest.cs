using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// What a report's row holds about its sections after it is created or edited by a caller that names none: the
    /// starting numbers are written out once, a report from before stays as it was, and whatever a later version of
    /// Lighthouse stored is still there.
    /// </summary>
    [TestFixture]
    public class ReportSectionsAreKeptTest : ThenAndNowReportsAtThePortTest
    {
        private const string StartingSections =
            """
            [
              { "id": "cycle-time", "kind": "metric", "settings": { "numbers": ["p85", "p50"] } },
              { "id": "throughput", "kind": "metric", "settings": { "numbers": ["total", "perDay"] } },
              { "id": "wip", "kind": "metric", "settings": { "numbers": ["median", "max"] } },
              { "id": "work-item-age", "kind": "metric", "settings": { "numbers": ["median", "max"] } },
              { "id": "arrivals", "kind": "metric", "settings": { "numbers": ["total", "perDay"] } }
            ]
            """;

        private const string SectionsOfALaterVersion =
            """
            [
              { "id": "wip", "kind": "metric", "settings": { "numbers": ["average", "p99"], "showTrend": true } },
              { "id": "chart-1", "kind": "chart", "settings": { "chart": "cycle-time-scatterplot" } },
              { "id": "cycle-time", "kind": "metric", "settings": { "numbers": ["p85"] } }
            ]
            """;

        private const string NotesChoiceOfALaterVersion = """{ "with": "initials" }""";

        private static readonly string[] CycleTimeAlone = [CycleTime];

        private static readonly string[] ThroughputAndWip = ["throughput", "wip"];

        private static readonly string[] ThroughputWipAndTheUnknown = ["throughput", "wip", "signals", "flow-debt"];

        [Test]
        public async Task A_report_created_without_a_choice_stores_the_numbers_it_starts_with()
        {
            var unit = ATeam(Lightspeed);

            var reportId = await GivenTheAdminCreated(unit, AReport());

            var stored = ThePayloadStoredFor(reportId);
            Assert.That(JsonNode.DeepEquals(stored["sections"], JsonNode.Parse(StartingSections)), Is.True, $"WHAT: the new report stores the sections {stored["sections"]?.ToJsonString() ?? "none"}. WHY: a report without them reads as one from before and shows every number, and a later change of the starting numbers must not change this report. HOW: write every section out on creation, hidden ones too, with its starting numbers.");
        }

        [Test]
        public async Task An_edit_of_name_and_shown_metrics_keeps_everything_a_later_version_stored()
        {
            var unit = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(unit, AReport());
            TheStoredPayloadIsReshaped(reportId, payload =>
            {
                payload["sections"] = JsonNode.Parse(SectionsOfALaterVersion);
                payload["notesInPdf"] = JsonNode.Parse(NotesChoiceOfALaterVersion);
            });
            TheStoredShownListIsReshaped(reportId, "signals", CycleTime, "flow-debt");
            var opened = TheReport(unit, reportId);

            var edited = await EditTheReport(unit, reportId, new ReportEdit("Revised", ThroughputAndWip, opened.ConcurrencyToken, null));

            var stored = ThePayloadStoredFor(reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.ShownMetricKeys, Is.EqualTo(CycleTimeAlone), "WHAT: the report opens with other metrics than the one this version knows. WHY: it cannot show a metric it does not know. HOW: leave unknown metrics out of the answer.");
                Assert.That((edited.Status, edited.Value?.Name), Is.EqualTo((ReportOutcomeStatus.Done, "Revised")), "WHAT: the edit was not saved. WHY: a report a later version changed can still be edited. HOW: do not refuse what the caller never sent.");
                Assert.That(TheShownListStoredFor(reportId), Is.EqualTo(ThroughputWipAndTheUnknown), "WHAT: the shown list on the row is another. WHY: the caller was never shown the unknown metrics, so leaving them out is no wish to hide them. HOW: store the metrics asked for, then the stored ones this version does not know, in their order.");
                Assert.That(JsonNode.DeepEquals(stored["sections"], JsonNode.Parse(SectionsOfALaterVersion)), Is.True, $"WHAT: the edit left the sections {stored["sections"]?.ToJsonString()}. WHY: it named none. HOW: leave the stored sections alone, unknown ones included.");
                Assert.That(JsonNode.DeepEquals(stored["notesInPdf"], JsonNode.Parse(NotesChoiceOfALaterVersion)), Is.True, $"WHAT: the edit left the notes choice {stored["notesInPdf"]?.ToJsonString()}. WHY: it did not name it. HOW: leave the stored value alone, whatever its shape.");
            }
        }

        [Test]
        public async Task Renaming_a_report_from_before_writes_no_sections_and_no_notes_choice()
        {
            var unit = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(unit, AReport());
            TheStoredPayloadIsReshaped(reportId, payload =>
            {
                payload.Remove("sections");
                payload.Remove("notesInPdf");
            });
            var before = TheStoredRowOf(reportId)["TemplatePayloadJson"];

            _ = await EditTheReport(unit, reportId, new ReportEdit("Revised", CycleTimeAlone, TheReport(unit, reportId).ConcurrencyToken, null));

            var after = TheStoredRowOf(reportId);
            Assert.That((after["Name"], after["TemplatePayloadJson"]), Is.EqualTo(("Revised", before)), "WHAT: renaming the report changed more than its name. WHY: a report from before stays as it is until someone changes its sections or its notes choice. HOW: write sections only when the edit names some.");
        }

        private JsonObject ThePayloadStoredFor(int reportId)
            => JsonNode.Parse(TheStoredRowOf(reportId)["TemplatePayloadJson"]!)!.AsObject();

        private IReadOnlyList<string> TheShownListStoredFor(int reportId)
            => [.. JsonNode.Parse(TheStoredRowOf(reportId)["ShownMetricKeysJson"]!)!.AsArray().Select(key => key!.GetValue<string>())];
    }
}
