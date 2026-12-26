using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// The order a report's creator gave its sections holds for hidden ones too: a section moved while it is not shown
    /// is where it was put when it is shown again.
    /// </summary>
    [TestFixture]
    public class ReportSectionOrderTest : ThenAndNowReportsAtThePortTest
    {
        private const string Throughput = "throughput";

        private const string Wip = "wip";

        private static readonly string[] AllThree = [CycleTime, Wip, Throughput];

        private static readonly string[] WithoutThroughput = [CycleTime, Wip];

        private static readonly string[] ThroughputMovedToTheTop = [Throughput, CycleTime, Wip, "work-item-age", "arrivals"];

        [Test]
        public async Task A_section_moved_while_hidden_is_in_that_place_when_shown_again()
        {
            var unit = ATeam(Lightspeed);
            var reportId = await GivenTheAdminCreated(unit, AReport() with { ShownMetricKeys = AllThree });
            var movedAndHidden = new ReportEdit("Moved", WithoutThroughput, TheReport(unit, reportId).ConcurrencyToken, null)
            {
                Layout = new ReportLayoutChoice([.. ThroughputMovedToTheTop.Select(id => new AskedSection(id, null))]),
            };
            var hidden = await EditTheReport(unit, reportId, movedAndHidden);

            var shownAgain = await EditTheReport(unit, reportId, new ReportEdit("Moved", AllThree, TheReport(unit, reportId).ConcurrencyToken, null));

            var order = JsonNode.Parse(TheStoredRowOf(reportId)["TemplatePayloadJson"]!)!["sections"]!.AsArray().Select(section => section!["id"]!.GetValue<string>()).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((hidden.Status, shownAgain.Status), Is.EqualTo((ReportOutcomeStatus.Done, ReportOutcomeStatus.Done)), "WHAT: moving and hiding, or showing again, was not saved. WHY: both are ordinary edits. HOW: accept an order that names hidden sections.");
                Assert.That(order, Is.EqualTo(ThroughputMovedToTheTop), $"WHAT: the report stores its sections as {string.Join(", ", order)}. WHY: a hidden section keeps the place its creator gave it. HOW: store the sections in the order asked, shown or not.");
            }
        }
    }
}
