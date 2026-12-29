using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>
    /// A report made of picked charts over a number of days back. It keeps what to show and never a number: whoever opens it
    /// asks for the numbers of the day.
    /// </summary>
    public class MetricsReportTemplate(ILighthouseClock clock) : IReportTemplate
    {
        public const string TemplateKey = "metrics";

        public string Key => TemplateKey;

        public bool IsForOneUnitOnly => true;

        public IReadOnlyList<string> MetricKeysFor(LevelRole ownerRole) => [];

        public IReadOnlyList<OfferedSection> OfferedSections() => [];

        public IReadOnlyList<string> ChartKeysFor(LevelRole ownerRole) => ReportChartCatalog.ChartsOn(ownerRole);

        public ReportOutcome<StoredReportContent> Freeze(ReportOwner owner, NewReport request, ReportLayoutChoice layout, ReportCalendar calendar)
        {
            // REST has no way to name charts, so a report asked for there has none.
            if (layout.Metrics is not { DaysBack: int daysBack, Sections: { } sectionsAsked })
            {
                return ReportOutcome<StoredReportContent>.Refused(ReportRefusalCodes.NoSection);
            }

            return ContentOf(
                MetricsReportRange.Of(daysBack),
                MetricsReportSections.New(sectionsAsked, owner.Role),
                (days, charts) => new MetricsReportPayload(days.Stored(), charts.Stored()).ToJson());
        }

        public ReportOutcome<StoredReportContent> Edit(Report report, ReportEdit edit, ReportCalendar calendar)
        {
            if (MetricsReportPayload.ReadToChange(report.TemplatePayloadJson) is not MetricsReportPayload stored || MetricsReportRange.Read(stored.Range) is not MetricsReportRange storedDays)
            {
                return ReportOutcome<StoredReportContent>.Unsupported(ReportRefusalCodes.TemplateNotSupported);
            }

            var storedCharts = MetricsReportSections.Read(stored.Sections, report.OwnedBy().Role);
            var asked = edit.Layout.Metrics;

            return ContentOf(
                asked?.DaysBack is int daysBack ? MetricsReportRange.Of(daysBack) : ReportOutcome<MetricsReportRange>.Done(storedDays),
                asked?.Sections is { } sections ? storedCharts.Edited(sections) : ReportOutcome<MetricsReportSections>.Done(storedCharts),
                (days, charts) => new MetricsReportPayload(days.WrittenInto(stored.Range), charts.Stored()).WrittenInto(report.TemplatePayloadJson));
        }

        public ReportRead Read(Report report, ReportCalendar calendar)
        {
            // Without its days the report would be shown for days nobody chose, so it is not opened at all.
            _ = RangeOf(report, PayloadOf(report));
            var owner = report.OwnedBy();

            return new ReportRead(report.Id, report.Name, report.TemplateKey, StoredUnitKind.ReportOwnerKindOf(owner.Unit), owner.Level, owner.Id, clock.ToInstanceDay(report.CreatedAt))
            {
                ConcurrencyToken = report.ConcurrencyToken,
            };
        }

        public ReportLayout Layout(Report report)
        {
            var payload = PayloadOf(report);
            var range = RangeOf(report, payload);
            var today = clock.Today;

            return ReportLayout.Empty with
            {
                Metrics = new MetricsReportContent(range.DaysBack, range.FirstDayUpTo(today), today, MetricsReportSections.Read(payload.Sections, report.OwnedBy().Role).Sections),
            };
        }

        public ReportSummary Summarise(Report report, ReportCalendar calendar)
        {
            var owner = report.OwnedBy();
            return new ReportSummary(report.Id, report.Name, report.TemplateKey, StoredUnitKind.ReportOwnerKindOf(owner.Unit), owner.Level, owner.Id, clock.ToInstanceDay(report.CreatedAt));
        }

        private static ReportOutcome<StoredReportContent> ContentOf(
            ReportOutcome<MetricsReportRange> range, ReportOutcome<MetricsReportSections> sections, Func<MetricsReportRange, MetricsReportSections, string> payloadWith)
            => range.Value is MetricsReportRange days && sections.Value is MetricsReportSections charts
                ? ReportOutcome<StoredReportContent>.Done(new StoredReportContent(payloadWith(days, charts), charts.StoredIds()))
                : new ReportOutcome<StoredReportContent>(ReportOutcomeStatus.Refused, null, range.Code ?? sections.Code);

        private static MetricsReportPayload PayloadOf(Report report)
            => MetricsReportPayload.FromJson(report.TemplatePayloadJson) ?? throw new JsonException($"Report {report.Id} holds no metrics report payload");

        private static MetricsReportRange RangeOf(Report report, MetricsReportPayload payload)
            => MetricsReportRange.Read(payload.Range) ?? throw new JsonException($"Report {report.Id} holds no number of days back this version can read");
    }
}
