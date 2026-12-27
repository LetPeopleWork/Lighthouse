using Lighthouse.Backend.Models;
using System.Text.Json;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Reports.Application
{
    [TestFixture]
    public class ThenAndNowTemplateTest
    {
        private static readonly ReportOwner Lightspeed = new ReportOwner(UnitId.ForTeam(42));

        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly string[] CycleTimeShown = [CycleTimeReportMetric.MetricKey];

        private static readonly string[] TheUnknownSectionAndNumber = ["chart-1", "cycle-time p99"];

        private static readonly string[] CycleTimeShownTwice = [CycleTimeReportMetric.MetricKey, CycleTimeReportMetric.MetricKey];

        [TestCase(90, null)]
        [TestCase(null, null)]
        [TestCase(45, "now-length-differs-from-then")]
        [TestCase(13, "now-length-differs-from-then")]
        public void A_Now_length_is_frozen_only_when_absent_or_equal_to_Thens_and_never_stored(int? nowLengthDays, string? expectedRefusal)
        {
            var frozen = Subject().Freeze(
                Lightspeed,
                new NewReport(ThenAndNowTemplate.TemplateKey, "Engagement start", CycleTimeShown, new NewThenAndNow(Today, 90, nowLengthDays)),
                ReportLayoutChoice.NotNamed,
                new ReportCalendar(Today, 365));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(frozen.Code, Is.EqualTo(expectedRefusal),
                    "WHAT: the freeze answered another refusal. WHY: Now is always as long as Then. HOW: refuse an unequal Now with now-length-differs-from-then.");
                Assert.That(frozen.Value?.Contains("nowLengthDays", StringComparison.OrdinalIgnoreCase) ?? false, Is.False,
                    "WHAT: the frozen payload stores a Now length. WHY: Now is worked out from Then's length on every read. HOW: write no Now length.");
            }
        }

        [Test]
        public void A_new_report_stores_a_notes_choice_only_when_one_was_named()
        {
            static string Frozen(ReportLayoutChoice layout) => Subject().Freeze(
                Lightspeed,
                new NewReport(ThenAndNowTemplate.TemplateKey, "Engagement start", CycleTimeShown, new NewThenAndNow(Today, 90, 90)),
                layout,
                new ReportCalendar(Today, 365)).Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Frozen(ReportLayoutChoice.NotNamed), Does.Not.Contain("notesInPdf"));
                Assert.That(Frozen(new ReportLayoutChoice(Sections: null, ReportNotesChoice.None)), Does.Contain("\"notesInPdf\":\"none\""));
            }
        }

        [Test]
        public void A_stored_report_that_repeats_a_shown_metric_reads_it_back_once()
        {
            var calendar = new ReportCalendar(Today, 365);
            var subject = Subject();
            var frozen = subject.Freeze(
                Lightspeed,
                new NewReport(ThenAndNowTemplate.TemplateKey, "Engagement start", CycleTimeShown, new NewThenAndNow(Today, 90, 90)),
                ReportLayoutChoice.NotNamed,
                calendar);
            var report = Report.For(Lightspeed, ThenAndNowTemplate.TemplateKey, "Engagement start", new DateTime(2026, 10, 2, 7, 0, 0, DateTimeKind.Utc));
            report.TemplatePayloadJson = frozen.Value ?? "{}";
            report.ShownMetricKeysJson = JsonSerializer.Serialize(CycleTimeShownTwice);

            var read = subject.Read(report, calendar);

            Assert.That(read.ShownMetricKeys, Is.EqualTo(CycleTimeShown));
        }

        [Test]
        public void A_stored_section_and_number_this_version_does_not_know_are_logged_with_their_report()
        {
            var logger = new RecordingLogger<ThenAndNowTemplate>();
            var report = Report.For(Lightspeed, ThenAndNowTemplate.TemplateKey, "Engagement start", new DateTime(2026, 10, 2, 7, 0, 0, DateTimeKind.Utc));
            report.Id = 17;
            report.TemplatePayloadJson = """{"sections":[{"id":"chart-1","kind":"chart"},{"id":"cycle-time","kind":"metric","settings":{"numbers":["p99"]}}]}""";

            Subject(logger).Layout(report);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(logger.Everything.Select(line => line.Properties["Section"]), Is.EqualTo(TheUnknownSectionAndNumber));
                Assert.That(logger.Everything.Select(line => line.Properties["ReportId"]), Is.All.EqualTo(17));
            }
        }

        private static ThenAndNowTemplate Subject(ILogger<ThenAndNowTemplate>? logger = null)
        {
            var series = new Mock<IReportMetricSeries>();
            series.Setup(s => s.CycleTimePercentiles(Lightspeed, It.IsAny<ReportWindow>())).Returns(new CycleTimePercentiles(6, 11, 21, 30, 20));
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 10, 2, 7, 0, 0, TimeSpan.Zero));
            return new ThenAndNowTemplate(new ReportMetricCatalog([new CycleTimeReportMetric(series.Object)]), clock, logger ?? NullLogger<ThenAndNowTemplate>.Instance);
        }
    }
}
