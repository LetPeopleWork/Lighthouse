using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.Reports.Application
{
    [TestFixture]
    public class MetricsReportTemplateTest
    {
        [Test]
        public void A_metrics_report_cannot_be_changed_yet()
        {
            var now = new DateTimeOffset(2026, 10, 2, 7, 0, 0, TimeSpan.Zero);
            var report = Report.For(new ReportOwner(new UnitId(LevelId.FromNumber(1), 7)), MetricsReportTemplate.TemplateKey, "Flow", now.UtcDateTime);
            report.TemplatePayloadJson = """{"range":{"daysBack":90},"sections":[]}""";

            var edited = new MetricsReportTemplate(new FakeLighthouseClock(now))
                .Edit(report, new ReportEdit("Renamed", [], report.ConcurrencyToken, null), new ReportCalendar(new DateOnly(2026, 10, 2), 365));

            Assert.That((edited.Code, edited.Value), Is.EqualTo((ReportRefusalCodes.TemplateNotSupported, (StoredReportContent?)null)));
        }
    }
}
