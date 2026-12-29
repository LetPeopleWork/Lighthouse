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
        public void A_report_whose_sections_are_no_list_cannot_even_be_renamed()
        {
            var edited = Renamed("""{"range":{"daysBack":90},"sections":{"left":[]}}""");

            Assert.That((edited.Status, edited.Code), Is.EqualTo((ReportOutcomeStatus.Unsupported, ReportRefusalCodes.TemplateNotSupported)));
        }

        [Test]
        public void A_report_of_which_this_version_shows_no_section_can_still_be_renamed()
        {
            const string stored = """{"range":{"daysBack":90},"sections":[{"id":"intro","kind":"text"}]}""";

            var edited = Renamed(stored);

            Assert.That((edited.Value?.PayloadJson, string.Join(",", edited.Value?.ShownIds ?? [])), Is.EqualTo((stored, "intro")));
        }

        private static ReportOutcome<StoredReportContent> Renamed(string stored)
        {
            var report = Report.For(Checkout, MetricsReportTemplate.TemplateKey, "Flow", Now.UtcDateTime);
            report.TemplatePayloadJson = stored;
            return Subject().Edit(report, new ReportEdit("Renamed", [], report.ConcurrencyToken, null), Calendar);
        }

        private static MetricsReportTemplate Subject() => new(new FakeLighthouseClock(Now));
    }
}
