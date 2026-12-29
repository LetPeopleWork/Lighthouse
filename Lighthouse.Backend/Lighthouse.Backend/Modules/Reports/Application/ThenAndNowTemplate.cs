using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>
    /// Then is frozen at creation: every metric that applies to the owner is captured over Then's window and kept on
    /// the row. Now is never stored: each read computes it afresh, as long as Then and ending today.
    /// </summary>
    public class ThenAndNowTemplate(ReportMetricCatalog catalog, ILighthouseClock clock, ILogger<ThenAndNowTemplate> logger) : IReportTemplate
    {
        public const string TemplateKey = NewReportFactory.ThenAndNowTemplateKey;

        private const string SectionsMember = "sections";

        public string Key => TemplateKey;

        public bool IsForOneUnitOnly => false;

        public IReadOnlyList<string> ChartKeysFor(LevelRole ownerRole) => [];

        public IReadOnlyList<string> MetricKeysFor(LevelRole ownerRole) => [.. catalog.For(ownerRole).Select(metric => metric.Key)];

        public IReadOnlyList<OfferedSection> OfferedSections() => [.. catalog.All.Select(metric => metric.Offered)];

        private List<OfferedSection> SectionsOfferedTo(LevelRole ownerRole) => [.. catalog.For(ownerRole).Select(metric => metric.Offered)];

        private HashSet<string> KnownMetricKeys(LevelRole ownerRole) => [.. MetricKeysFor(ownerRole)];

        public ReportOutcome<StoredReportContent> Freeze(ReportOwner owner, NewReport request, ReportLayoutChoice layout, ReportCalendar calendar)
        {
            if (ShownMetricsRefusal(request.ShownMetricKeys, owner.Role) is string shownRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(shownRefusal);
            }

            var sections = ReportSections.Starting(SectionsOfferedTo(owner.Role), layout, request.ShownMetricKeys);
            if (sections.Code is string sectionsRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(sectionsRefusal);
            }

            if (request.ThenAndNow is not NewThenAndNow settings)
            {
                return ReportOutcome<StoredReportContent>.Refused(ReportRefusalCodes.ThenTooShort);
            }

            if (ReportWindowPolicy.ThenRefusal(settings.ThenEndDate, settings.ThenLengthDays, calendar.Today, calendar.DoneItemsCutoffDays) is string thenRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(thenRefusal);
            }

            if (ReportWindow.EndingOn(settings.ThenEndDate, settings.ThenLengthDays) is not ReportWindow thenWindow)
            {
                return ReportOutcome<StoredReportContent>.Refused(ReportRefusalCodes.ThenTooLong);
            }

            if (ReportWindowPolicy.NowLengthRefusal(settings.NowLengthDays, settings.ThenLengthDays) is string nowRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(nowRefusal);
            }

            var captures = catalog.For(owner.Role).ToDictionary(metric => metric.Key, metric => metric.CaptureThen(owner, thenWindow));

            var payload = new ThenAndNowPayload
            {
                ThenWindow = thenWindow,
                Captures = captures,
                Sections = sections.Value?.Stored,
            };

            return ReportOutcome<StoredReportContent>.Done(new StoredReportContent(payload.ToJson(), request.ShownMetricKeys));
        }

        // The stored payload is edited as a JSON tree rather than through the payload record, so members a later
        // version wrote, which this one cannot name, survive the edit untouched.
        public ReportOutcome<StoredReportContent> Edit(Report report, ReportEdit edit, ReportCalendar calendar)
        {
            var ownerRole = report.OwnedBy().Role;
            if (ShownMetricsRefusal(edit.ShownMetricKeys, ownerRole) is string shownRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(shownRefusal);
            }

            var stored = PayloadOf(report);
            var captured = stored.Captures ?? [];
            if (!edit.ShownMetricKeys.All(captured.ContainsKey))
            {
                return ReportOutcome<StoredReportContent>.Refused(ReportRefusalCodes.MetricNotCaptured);
            }

            var sections = ReportSections.Read(stored.Sections, SectionsOfferedTo(ownerRole)).Edited(edit.Layout, edit.ShownMetricKeys);
            if (sections.Code is string sectionsRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(sectionsRefusal);
            }

            var payload = JsonNode.Parse(report.TemplatePayloadJson) as JsonObject
                ?? throw new JsonException($"Report {report.Id} holds no Then & Now payload");

            var thenLengthDays = (stored.ThenWindow ?? throw new JsonException($"Report {report.Id} holds no Then window")).LengthDays;
            if (ReportWindowPolicy.NowLengthRefusal(edit.RequestedNowLengthDays, thenLengthDays) is string nowRefusal)
            {
                return ReportOutcome<StoredReportContent>.Refused(nowRefusal);
            }

            if (edit.Layout.Sections is not null)
            {
                payload[SectionsMember] = sections.Value;
            }

            var known = KnownMetricKeys(ownerRole);
            return ReportOutcome<StoredReportContent>.Done(new StoredReportContent(
                payload.ToJsonString(),
                [.. edit.ShownMetricKeys, .. ShownMetricKeysOf(report).Where(key => !known.Contains(key))]));
        }

        public ReportRead Read(Report report, ReportCalendar calendar)
        {
            var payload = PayloadOf(report);
            var owner = report.OwnedBy();
            var thenWindow = payload.ThenWindow ?? throw new JsonException($"Report {report.Id} holds no Then window");
            var nowWindow = thenWindow.NowEndingOn(calendar.Today)
                ?? throw new JsonException($"Report {report.Id} holds a Then of {thenWindow.LengthDays} days, longer than the calendar reaches");

            var known = KnownMetricKeys(owner.Role);
            var storedShown = ShownMetricKeysOf(report);
            LogKeysNotInTheCatalog(report, owner, known, [.. storedShown, .. payload.Captures?.Keys.ToList() ?? []]);

            var metrics = new Dictionary<string, MetricRead>();
            foreach (var metric in catalog.For(owner.Role))
            {
                if (CaptureOf(payload, metric.Key) is JsonObject capture)
                {
                    metrics[metric.Key] = metric.Read(capture, owner, nowWindow);
                }
            }

            return new ReportRead(report.Id, report.Name, report.TemplateKey, StoredUnitKind.ReportOwnerKindOf(owner.Unit), owner.Level, owner.Id, clock.ToInstanceDay(report.CreatedAt))
            {
                ConcurrencyToken = report.ConcurrencyToken,
                ShownMetricKeys = [.. storedShown.Where(known.Contains).Distinct()],
                ThenAndNow = new ThenAndNowRead(thenWindow, nowWindow, IsRebuildable(thenWindow, calendar), metrics),
            };
        }

        public ReportLayout Layout(Report report)
        {
            var owner = report.OwnedBy();
            var payload = PayloadOf(report);
            var sections = ReportSections.Read(payload.Sections, SectionsOfferedTo(owner.Role));
            foreach (var leftOut in sections.LeftOut())
            {
                logger.LogWarning("Stored report {ReportId} of level {OwnerLevel} unit {OwnerId} holds section or number {Section}, which this version does not know; it is skipped",
                    report.Id, owner.Level, owner.Id, leftOut);
            }

            return new ReportLayout(sections.Sections);
        }

        public ReportSummary Summarise(Report report, ReportCalendar calendar)
        {
            var owner = report.OwnedBy();
            var thenWindow = PayloadOf(report).ThenWindow;

            return new ReportSummary(report.Id, report.Name, report.TemplateKey, StoredUnitKind.ReportOwnerKindOf(owner.Unit), owner.Level, owner.Id, clock.ToInstanceDay(report.CreatedAt))
            {
                ThenAndNow = thenWindow is null ? null : new ThenAndNowSummary(IsRebuildable(thenWindow, calendar)),
            };
        }

        private string? ShownMetricsRefusal(IReadOnlyList<string>? shown, LevelRole ownerRole)
        {
            if (shown is not { Count: > 0 })
            {
                return ReportRefusalCodes.NoMetricShown;
            }

            if (!shown.All(KnownMetricKeys(ownerRole).Contains))
            {
                return ReportRefusalCodes.UnknownMetric;
            }

            return shown.Distinct().Count() == shown.Count ? null : ReportRefusalCodes.DuplicateMetric;
        }

        // A newer version may have stored a metric this one has never heard of; the report still opens without it.
        private void LogKeysNotInTheCatalog(Report report, ReportOwner owner, HashSet<string> known, List<string> stored)
        {
            foreach (var key in stored.Distinct().Where(key => !known.Contains(key)))
            {
                logger.LogWarning("Stored report {ReportId} of level {OwnerLevel} unit {OwnerId} holds metric {MetricKey}, which this version does not know; it is skipped",
                    report.Id, owner.Level, owner.Id, key);
            }
        }

        private static bool IsRebuildable(ReportWindow thenWindow, ReportCalendar calendar)
            => ReportWindowPolicy.ThenRebuildable(thenWindow.Start, calendar.Today, calendar.DoneItemsCutoffDays);

        private static ThenAndNowPayload PayloadOf(Report report)
            => ThenAndNowPayload.FromJson(report.TemplatePayloadJson) ?? throw new JsonException($"Report {report.Id} holds no Then & Now payload");

        private static JsonObject? CaptureOf(ThenAndNowPayload payload, string metricKey)
            => payload.Captures?.GetValueOrDefault(metricKey);

        private static List<string> ShownMetricKeysOf(Report report)
            => JsonSerializer.Deserialize<List<string>>(report.ShownMetricKeysJson, ThenAndNowPayload.JsonOptions) ?? [];
    }
}
