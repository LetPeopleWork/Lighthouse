using Lighthouse.Backend.Models;
using System.Text.Json;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public class ReportQueries(IReportReader reader, IReportOwnerLookup owners, IEnumerable<IReportTemplate> templates, ILicenseService licenseService, ILighthouseClock clock, TimeProvider timeProvider, ILogger<ReportQueries> logger) : IReportQueries
    {
        public const double SlowReadMilliseconds = 2_000;

        private readonly List<IReportTemplate> templates = [.. templates];

        public ReportOutcome<ReportTemplatesRead> Templates(ReportOwner owner)
        {
            if (CalendarOf(owner) is not ReportCalendar calendar)
            {
                return ReportOutcome<ReportTemplatesRead>.NotFound();
            }

            var offered = templates
                .Select(template => new ReportTemplateRead(template.Key, [.. template.MetricKeysFor(owner.Role).Select(key => new ReportTemplateMetricRead(key))]))
                .ToList();

            return ReportOutcome<ReportTemplatesRead>.Done(new ReportTemplatesRead(
                calendar.Today,
                ReportWindowPolicy.EarliestStart(calendar.Today, calendar.DoneItemsCutoffDays),
                ReportWindowPolicy.MinimumLengthDays,
                offered));
        }

        public ReportOutcome<ReportList> List(ReportOwner owner)
        {
            if (CalendarOf(owner) is not ReportCalendar calendar)
            {
                return ReportOutcome<ReportList>.NotFound();
            }

            var reports = reader.ListForOwner(owner);
            var summaries = reports.Select(report => Summarise(report, owner, calendar)).ToList();
            var creation = CreationGiven(key => reports.Count(report => report.TemplateKey == key));

            return ReportOutcome<ReportList>.Done(new ReportList(summaries, creation.BlockedByLimit, creation.FreeLimit));
        }

        public ReportOutcome<ReportCreation> Creation(ReportOwner owner)
            => owners.Find(owner) is null
                ? ReportOutcome<ReportCreation>.NotFound()
                : ReportOutcome<ReportCreation>.Done(CreationGiven(key => reader.CountOfTemplate(owner, key)));

        public ReportOutcome<ReportsAcrossOwners> ListAcross(IReadOnlyCollection<ReportOwner> readable)
        {
            var named = owners.All().Where(row => readable.Contains(row.Owner)).ToDictionary(row => row.Owner);
            if (named.Count == 0)
            {
                return ReportOutcome<ReportsAcrossOwners>.Done(new ReportsAcrossOwners([]));
            }

            var started = timeProvider.GetTimestamp();
            var today = clock.Today;
            var summaries = reader.ListForOwners([.. named.Keys])
                .Where(report => named.ContainsKey(report.OwnedBy()))
                .Select(report => (Row: named[report.OwnedBy()], Report: report))
                .OrderBy(pair => pair.Row.Owner.Level)
                .ThenBy(pair => pair.Row.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(pair => pair.Report.Id)
                .Select(pair => Summarise(pair.Report, pair.Row.Owner, new ReportCalendar(today, pair.Row.DoneItemsCutoffDays)) with { OwnerName = pair.Row.Name })
                .ToList();

            var elapsedMs = timeProvider.GetElapsedTime(started).TotalMilliseconds;
            if (elapsedMs > SlowReadMilliseconds)
            {
                logger.LogWarning("report-list-slow: {Owners} owners with {Rows} reports took {ElapsedMs} ms to list", named.Count, summaries.Count, elapsedMs);
            }

            return ReportOutcome<ReportsAcrossOwners>.Done(new ReportsAcrossOwners(summaries));
        }

        public ReportOutcome<ReportCreationOptions> CreationOptions(IReadOnlyCollection<ReportOwner> readable)
        {
            var started = timeProvider.GetTimestamp();
            var today = clock.Today;
            var offered = templates
                .Where(template => !template.IsForOneUnitOnly)
                .Select(template => new ReportCreationTemplate(template.Key, Enum.GetValues<ReportOwnerKind>().ToDictionary(kind => kind, kind => template.MetricKeysFor(StoredUnitKind.UnitOf(kind, 0).Role))))
                .ToList();
            var readableOwners = owners.All()
                .Where(row => readable.Contains(row.Owner))
                .OrderBy(row => row.Owner.Level)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
                .Select(row => new ReportCreationOwner(StoredUnitKind.ReportOwnerKindOf(row.Owner.Unit), row.Owner.Level, row.Owner.Id, row.Name, ReportWindowPolicy.EarliestStart(today, row.DoneItemsCutoffDays)))
                .ToList();

            var elapsedMs = timeProvider.GetElapsedTime(started).TotalMilliseconds;
            if (elapsedMs > SlowReadMilliseconds)
            {
                logger.LogWarning("report-creation-options-slow: {Owners} owners took {ElapsedMs} ms to gather", readableOwners.Count, elapsedMs);
            }

            return ReportOutcome<ReportCreationOptions>.Done(new ReportCreationOptions(today, ReportWindowPolicy.MinimumLengthDays, offered, readableOwners));
        }

        public ReportOutcome<ReportRead> Get(ReportOwner owner, int reportId)
        {
            var started = timeProvider.GetTimestamp();
            if (CalendarOf(owner) is not ReportCalendar calendar || reader.GetForOwner(owner, reportId) is not Report report)
            {
                return ReportOutcome<ReportRead>.NotFound();
            }

            var outcome = ReadWithItsTemplate(report, template => template.Read(report, calendar));
            LogIfSlow(report, owner, timeProvider.GetElapsedTime(started).TotalMilliseconds);
            return outcome;
        }

        public string? TemplateKeyOf(ReportOwner owner, int reportId) => reader.GetForOwner(owner, reportId)?.TemplateKey;

        public ReportOutcome<ReportLayout> Layout(ReportOwner owner, int reportId)
            => reader.GetForOwner(owner, reportId) is Report report
                ? ReadWithItsTemplate(report, template => template.Layout(report) with { NotesInPdf = StoredNotesChoice.Read(report.TemplatePayloadJson) })
                : ReportOutcome<ReportLayout>.NotFound();

        public IReadOnlyList<OfferedSection> OfferedSections(string templateKey)
            => templates.Find(template => template.Key == templateKey)?.OfferedSections() ?? [];

        public IReadOnlyList<string> ChartKeys(string templateKey, LevelRole role)
            => templates.Find(template => template.Key == templateKey)?.ChartKeysFor(role) ?? [];

        private ReportCreation CreationGiven(Func<string, int> countOfTemplate)
        {
            var premium = licenseService.CanUsePremiumFeatures();
            var blocked = templates.Select(template => template.Key).Where(key => !ReportCapPolicy.MayCreate(premium, countOfTemplate(key))).ToList();

            return new ReportCreation(blocked.Count == templates.Count, ReportCapPolicy.CommunityCap, blocked);
        }

        private ReportOutcome<T> ReadWithItsTemplate<T>(Report report, Func<IReportTemplate, T> read)
        {
            if (TemplateOf(report) is not IReportTemplate template)
            {
                LogUnreadable(report, null);
                return ReportOutcome<T>.Unsupported(ReportRefusalCodes.TemplateNotSupported);
            }

            try
            {
                return ReportOutcome<T>.Done(read(template));
            }
            catch (JsonException exception)
            {
                LogUnreadable(report, exception);
                return ReportOutcome<T>.Unsupported(ReportRefusalCodes.TemplateNotSupported);
            }
        }

        private ReportSummary Summarise(Report report, ReportOwner owner, ReportCalendar calendar)
        {
            if (TemplateOf(report) is IReportTemplate template)
            {
                try
                {
                    return template.Summarise(report, calendar);
                }
                catch (JsonException exception)
                {
                    LogUnreadable(report, exception);
                }
            }

            return new ReportSummary(report.Id, report.Name, report.TemplateKey, StoredUnitKind.ReportOwnerKindOf(owner.Unit), owner.Level, owner.Id, clock.ToInstanceDay(report.CreatedAt));
        }

        private ReportCalendar? CalendarOf(ReportOwner owner)
            => owners.Find(owner) is ReportOwnerFacts facts ? new ReportCalendar(clock.Today, facts.DoneItemsCutoffDays) : null;

        private IReportTemplate? TemplateOf(Report report) => templates.Find(template => template.Key == report.TemplateKey);

        private void LogIfSlow(Report report, ReportOwner owner, double elapsedMs)
        {
            if (elapsedMs > SlowReadMilliseconds)
            {
                logger.LogWarning("report-read-slow: report {ReportId} of level {OwnerLevel} unit {OwnerId} with template {TemplateKey} took {ElapsedMs} ms to read",
                    report.Id, owner.Level, owner.Id, report.TemplateKey, elapsedMs);
            }
        }

        private void LogUnreadable(Report report, JsonException? exception)
        {
            logger.LogWarning(exception, "Stored report {ReportId} of template {TemplateKey} with payload schema version {PayloadSchemaVersion} cannot be read by this version",
                report.Id, report.TemplateKey, report.PayloadSchemaVersion);
        }
    }
}
