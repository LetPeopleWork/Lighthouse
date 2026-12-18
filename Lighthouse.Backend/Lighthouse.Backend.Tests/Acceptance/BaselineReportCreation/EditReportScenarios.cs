using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// An admin edits a report's name and which of its frozen metrics it shows; every reader sees the change on their
    /// next view. Then - its window and what it froze - is never edited and never recomputed, so a metric ticked later
    /// shows Then as it was on the day of creation. An edit saved over somebody else's is refused rather than silently
    /// winning. Which shown lists and Now lengths an edit may name is pinned on the template, in ThenAndNowTemplateEditTest.
    /// </summary>
    [TestFixture]
    public class EditReportScenarios : ThenAndNowReportsAtThePortTest
    {
        private const string SinceAugust = "Lightspeed engagement — since August";

        private const string Throughput = "throughput";

        private const string Total = "total";

        private const string PayloadColumn = "TemplatePayloadJson";

        private static readonly DateOnly ThenStarts = new(2026, 7, 5);

        private static readonly string[] SinceAugustAlone = [SinceAugust];

        private static readonly string[] OnlyCycleTime = [CycleTime];

        private static readonly string[] CycleTimeAndThroughput = [CycleTime, Throughput];

        private static readonly string[] MayChangeOnEdit = ["Name", "ShownMetricKeysJson", "ConcurrencyToken", PayloadColumn];

        [Test]
        public async Task An_admin_renames_a_report_and_every_reader_sees_the_new_name()
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var saved = await EditTheReport(lightspeed, reportId, AnEdit(TheReport(lightspeed, reportId), name: SinceAugust));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the edit was answered {saved.Status} {saved.Code}");
                Assert.That(ReportNamesIn(TheListOf(lightspeed)), Is.EqualTo(SinceAugustAlone));
            }
        }

        // Work Items that turn up for Then's days after creation must not reach the Throughput ticked later.
        [Test]
        public async Task Ticking_a_metric_that_was_frozen_but_hidden_shows_Then_as_it_was_on_the_day_of_creation()
        {
            var lightspeed = ATeam(Lightspeed);
            TheTeamFinishedPerDay(lightspeed, ThenStarts, [.. Enumerable.Repeat(1, 90)]);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            TheTeamFinishedPerDay(lightspeed, ThenStarts, [.. Enumerable.Repeat(1, 10)]);

            var saved = await EditTheReport(lightspeed, reportId, AnEdit(TheReport(lightspeed, reportId), shown: CycleTimeAndThroughput));

            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the edit was answered {saved.Status} {saved.Code}");
                Assert.That(report.ShownMetricKeys, Is.EqualTo(CycleTimeAndThroughput));
                Assert.That(ThenValueIn(report, Throughput, Total), Is.EqualTo(Shown(90, 90)));
            }
        }

        // A later version may have stored members this one does not know; an edit here must not strip them.
        [Test]
        public async Task An_edit_changes_the_name_and_the_shown_metrics_and_nothing_else()
        {
            TheInstanceHasAPremiumLicence();
            var lightspeed = ATeam(Lightspeed);
            TheTeamFinishedPerDay(lightspeed, ThenStarts, [.. Enumerable.Repeat(1, 90)]);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            var neighbourId = await GivenTheAdminCreated(lightspeed, AReport("Then & Now — hand-over"));
            TheStoredPayloadIsReshaped(reportId, payload => payload["authorNotes"] = new JsonObject { [CycleTime] = "a note a later version wrote" });
            var before = TheStoredRowOf(reportId);
            var neighbourBefore = TheStoredRowOf(neighbourId);

            var saved = await EditTheReport(lightspeed, reportId, AnEdit(TheReport(lightspeed, reportId), name: SinceAugust, shown: CycleTimeAndThroughput));

            var after = TheStoredRowOf(reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the edit was answered {saved.Status} {saved.Code}");
                Assert.That(after["Name"], Is.EqualTo(SinceAugust));
                Assert.That(NowWindowIn(TheReport(lightspeed, reportId)).LengthDays, Is.EqualTo(90), "Now is as long as Then and nothing says otherwise");
                Assert.That(after["ShownMetricKeysJson"], Is.Not.EqualTo(before["ShownMetricKeysJson"]));
                Assert.That(after["ConcurrencyToken"], Is.Not.EqualTo(before["ConcurrencyToken"]));
                Assert.That(WithoutTheMayChangeColumns(after), Is.EqualTo(WithoutTheMayChangeColumns(before)),
                    "owner, type, creation and payload version stay as they were");
                Assert.That(JsonNode.DeepEquals(PayloadOf(after), PayloadOf(before)), Is.True,
                    $"Then, every capture and the members a later version wrote stay as they were: {after[PayloadColumn]}");
                Assert.That(TheStoredRowOf(neighbourId), Is.EqualTo(neighbourBefore), "the Team's other report is not written");
            }
        }

        // Two admins of the Team opened the same report; the one who saves second has not seen the first's change.
        // The save fails as a concurrency conflict, which the route answers 409.
        [Test]
        public async Task A_save_over_another_admins_change_is_refused_and_overwrites_nothing()
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            var openedByBoth = TheReport(lightspeed, reportId);

            var renamed = await EditTheReport(lightspeed, reportId, AnEdit(openedByBoth, name: SinceAugust));

            Assert.That(renamed.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the first edit was answered {renamed.Status} {renamed.Code}");
            await Assert.ThatAsync(() => EditTheReport(lightspeed, reportId, AnEdit(openedByBoth, shown: CycleTimeAndThroughput)), Throws.InstanceOf<DbUpdateConcurrencyException>());
            var report = TheReport(lightspeed, reportId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(report.Name, Is.EqualTo(SinceAugust));
                Assert.That(report.ShownMetricKeys, Is.EqualTo(OnlyCycleTime));
            }
        }

        // One refusal of the service's own and one the template hands back: neither writes any column.
        [TestCase("", null, ReportRefusalCodes.NameMissing)]
        [TestCase(SinceAugust, 45, ReportRefusalCodes.NowLengthDiffersFromThen)]
        public async Task A_refused_edit_changes_nothing(string name, int? nowLengthDays, string reason)
        {
            var lightspeed = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());
            var before = TheStoredRowOf(reportId);

            var refused = await EditTheReport(lightspeed, reportId, AnEdit(TheReport(lightspeed, reportId), name: name, nowLengthDays: nowLengthDays));

            ThenItIsRefusedFor(refused, reason);
            Assert.That(TheStoredRowOf(reportId), Is.EqualTo(before), "a refused edit writes nothing");
        }

        [Test]
        public async Task Editing_through_another_Teams_address_changes_nothing()
        {
            var lightspeed = ATeam(Lightspeed);
            var zenith = ATeam(Zenith);
            var reportId = await GivenTheAdminCreated(lightspeed, AReport());

            var refused = await EditTheReport(zenith, reportId, AnEdit(TheReport(lightspeed, reportId), name: SinceAugust));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
                Assert.That(TheReport(lightspeed, reportId).Name, Is.EqualTo(EngagementStart));
            }
        }

        // --- Steps ---

        /// <summary>What the edit dialog sends: the report as read, with the changed name or shown metrics, and the version it was read at.</summary>
        private static ReportEdit AnEdit(ReportRead asRead, string? name = null, string[]? shown = null, int? nowLengthDays = null)
            => new(name ?? asRead.Name, shown ?? asRead.ShownMetricKeys, asRead.ConcurrencyToken, nowLengthDays);

        private static Dictionary<string, string?> WithoutTheMayChangeColumns(Dictionary<string, string?> row)
            => row.Where(column => !MayChangeOnEdit.Contains(column.Key)).ToDictionary(column => column.Key, column => column.Value);

        private static JsonObject PayloadOf(Dictionary<string, string?> row) => JsonNode.Parse(row[PayloadColumn] ?? "{}")!.AsObject();
    }
}
