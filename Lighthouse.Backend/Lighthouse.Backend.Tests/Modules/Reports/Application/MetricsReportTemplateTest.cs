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
        private static readonly DateTimeOffset Now = new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero);

        private static readonly ReportOwner Checkout = new(new UnitId(LevelId.FromNumber(1), 7));

        private static readonly ReportCalendar Calendar = new(new DateOnly(2026, 10, 2), 365);

        [Test]
        public void With_its_days_and_its_charts_both_wrong_a_new_report_is_refused_for_its_days()
        {
            var asked = ReportLayoutChoice.NotNamed with { Metrics = new AskedMetricsReport(0, [new AskedMetricsSection("burn-up")]) };

            var frozen = Subject().Freeze(Checkout, new NewReport(MetricsReportTemplate.TemplateKey, "Flow", [], null), asked, Calendar);

            Assert.That((frozen.Code, frozen.Value), Is.EqualTo((ReportRefusalCodes.RangeOutOfBounds, (StoredReportContent?)null)));
        }

        [Test]
        public void A_metrics_report_cannot_be_changed_yet()
        {
            var report = Report.For(Checkout, MetricsReportTemplate.TemplateKey, "Flow", Now.UtcDateTime);
            report.TemplatePayloadJson = """{"range":{"daysBack":90},"sections":[]}""";

            var edited = Subject().Edit(report, new ReportEdit("Renamed", [], report.ConcurrencyToken, null), Calendar);

            Assert.That((edited.Code, edited.Value), Is.EqualTo((ReportRefusalCodes.TemplateNotSupported, (StoredReportContent?)null)));
        }

        private static MetricsReportTemplate Subject() => new(new FakeLighthouseClock(Now));
    }
}
