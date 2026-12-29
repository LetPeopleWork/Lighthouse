using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSections
{
    /// <summary>
    /// What a caller of the REST addresses can do with a metrics report: list it, open it without its content and delete it.
    /// Those addresses have no way to name a chart, so none can be made there.
    /// </summary>
    [TestFixture]
    public class MetricsReportsWithoutGraphQlTest : ThenAndNowReportsAtThePortTest
    {
        private const string Metrics = "metrics";

        [Test]
        public async Task A_metrics_report_asked_for_without_charts_is_refused_and_not_stored()
        {
            var lightspeed = ATeam(Lightspeed);

            var created = await CreateAReport(lightspeed, new NewReport(Metrics, "Flow", [], null));

            ThenItIsRefusedFor(created, ReportRefusalCodes.NoSection);
            ThenTheOwnerHoldsNoReport(lightspeed);
        }

        [Test]
        public async Task A_stored_metrics_report_is_listed_opens_without_content_and_can_be_deleted()
        {
            var lightspeed = ATeam(Lightspeed);
            var id = await GivenTheAdminCreated(lightspeed, AReport("Flow"));
            TheStoredReportBecomesOfType(id, Metrics);
            TheStoredPayloadIsReshaped(id, payload =>
            {
                payload.Clear();
                payload["range"] = JsonNode.Parse("""{"daysBack":90}""");
                payload["sections"] = JsonNode.Parse("""[{"id":"s1","kind":"chart","settings":{"chart":"throughput"}}]""");
            });
            TheStoredShownListIsReshaped(id, "s1");

            var listed = TheListOf(lightspeed).Reports.Single();
            var opened = TheReport(lightspeed, id);
            var deleted = await DeleteTheReport(lightspeed, id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((listed.Name, listed.TemplateKey, listed.ThenAndNow), Is.EqualTo(("Flow", Metrics, (ThenAndNowSummary?)null)));
                Assert.That((opened.Name, opened.TemplateKey, opened.ThenAndNow), Is.EqualTo(("Flow", Metrics, (ThenAndNowRead?)null)));
                Assert.That(opened.ShownMetricKeys, Is.Empty, "the ids of its sections are no metrics");
                Assert.That(deleted, Is.EqualTo(ReportOutcomeStatus.Done));
                Assert.That(StoredReports(), Is.Zero);
            }
        }
    }
}
