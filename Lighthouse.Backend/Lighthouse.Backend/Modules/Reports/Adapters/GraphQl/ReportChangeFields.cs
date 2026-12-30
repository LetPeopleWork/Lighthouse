using System.Text.Json;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>Creating, editing and deleting a report of one unit.</summary>
    [ExtendObjectType("Mutation")]
    public class ReportChangeFields
    {
        private const string InvalidRequest = "invalid-request";

        private const string OnlyAMetricsReportNamesCharts = "Only a metrics report takes a number of days back and sections in metrics, and a new one needs both.";

        private const string AMetricsReportNamesNothingElse = "A metrics report takes no windows, no shown metrics and no sections of another type of report.";

        [UnitWrite]
        public async Task<ReportPayload> CreateReport(UnitKey unit, NewReportInput report, IReportOwnerLookup owners, IReportCommands commands, IReportQueries queries)
        {
            var owner = UnitReportsField.OwnerOf(unit, owners);
            var newReport = NewReportOf(report);

            return Answer(await commands.Create(owner, newReport, LayoutChoiceOf(report)), owner, queries);
        }

        [UnitWrite]
        public async Task<ReportPayload> EditReport(UnitKey unit, int id, ReportEditInput edit, IReportOwnerLookup owners, IReportCommands commands, IReportQueries queries)
        {
            var owner = UnitReportsField.OwnerOf(unit, owners);
            if (queries.TemplateKeyOf(owner, id) is string templateKey && MixOfTypesIn(edit, templateKey) is string mix)
            {
                throw InvalidRequestSaying(mix);
            }

            var change = new ReportEdit(edit.Name, edit.ShownMetricKeys, edit.ConcurrencyToken, edit.ThenAndNow?.NowLengthDays) { Layout = LayoutChoiceOf(edit) };

            return await UnlessChangedMeanwhile(
                async () => Answer(await commands.Edit(owner, id, change), owner, queries),
                ReportPayload.Refused(ReportRefusal.ChangedMeanwhile));
        }

        [UnitWrite]
        public async Task<DeleteReportPayload> DeleteReport(UnitKey unit, int id, IReportOwnerLookup owners, IReportCommands commands)
        {
            var owner = UnitReportsField.OwnerOf(unit, owners);

            return await UnlessChangedMeanwhile(
                async () => new DeleteReportPayload(await commands.Delete(owner, id) == ReportOutcomeStatus.Done ? null : ReportRefusal.NotFound),
                new DeleteReportPayload(ReportRefusal.ChangedMeanwhile));
        }

        internal static NewReport NewReportOf(NewReportInput report)
        {
            if (MixOfTypesIn(report) is string mix)
            {
                throw InvalidRequestSaying(mix);
            }

            var thenAndNow = report.ThenAndNow is { } windows ? new NewThenAndNow(windows.ThenEndDate, windows.ThenLengthDays, windows.NowLengthDays) : null;
            return NewReportFactory.Of(report.TemplateKey, report.Name, report.ShownMetricKeys, thenAndNow)
                ?? throw InvalidRequestSaying(NewReportFactory.ThenAndNowIncomplete);
        }

        internal static ReportLayoutChoice LayoutChoiceOf(NewReportInput report)
            => LayoutChoiceOf(report.Sections, report.NotesInPdf) with
            {
                Metrics = report.Metrics is { } metrics ? new AskedMetricsReport(metrics.DaysBack, [.. metrics.Sections.Select(section => new AskedMetricsSection(section.Chart, Title: section.Title, Settings: section.Settings?.Named(), ShowChart: section.ShowChart, List: section.List?.Named()))]) : null,
            };

        private static ReportLayoutChoice LayoutChoiceOf(ReportEditInput edit)
            => LayoutChoiceOf(edit.Sections, edit.NotesInPdf) with
            {
                Metrics = edit.Metrics is { } metrics ? new AskedMetricsReport(metrics.DaysBack, metrics.Sections?.Select(section => new AskedMetricsSection(section.Chart, section.Id, section.Title, section.Settings?.Named(), section.ShowChart, ListChangeOf(section.List))).ToList()) : null,
            };

        private static ReportLayoutChoice LayoutChoiceOf(IReadOnlyList<ReportSectionInput>? sections, ReportNotesInPdf? notesInPdf)
            => new(
                sections is null ? null : [.. sections.Select(section => new AskedSection(section.Id, section.MetricSettings?.Numbers))],
                notesInPdf is { } asked ? NotesChoiceOf(asked) : null);

        // A list left out stays, so it is told apart from one named as null, which is removed.
        private static JsonElement? ListChangeOf(Optional<MetricsReportListInput?> list)
        {
            if (!list.HasValue)
            {
                return null;
            }

            return list.Value?.Named() ?? JsonSerializer.SerializeToElement<object?>(null);
        }

        private static string? MixOfTypesIn(NewReportInput report)
        {
            var isMetricsReport = report.TemplateKey == MetricsReportTemplate.TemplateKey;
            if (isMetricsReport != report.Metrics is not null)
            {
                return OnlyAMetricsReportNamesCharts;
            }

            return isMetricsReport && (report.ThenAndNow is not null || NamesMetrics(report.Sections, report.ShownMetricKeys))
                ? AMetricsReportNamesNothingElse
                : null;
        }

        private static string? MixOfTypesIn(ReportEditInput edit, string templateKey)
        {
            if (templateKey != MetricsReportTemplate.TemplateKey)
            {
                return edit.Metrics is null ? null : OnlyAMetricsReportNamesCharts;
            }

            return edit.ThenAndNow is not null || NamesMetrics(edit.Sections, edit.ShownMetricKeys) ? AMetricsReportNamesNothingElse : null;
        }

        private static bool NamesMetrics(IReadOnlyList<ReportSectionInput>? sections, IReadOnlyList<string> shownMetricKeys)
            => sections is not null || shownMetricKeys.Count > 0;

#pragma warning disable CS8524 // Every named choice has an arm, so a new one fails the build; an int cast outside the enum is not a choice.
        private static ReportNotesChoice NotesChoiceOf(ReportNotesInPdf asked) => asked switch
        {
            ReportNotesInPdf.WithNames => ReportNotesChoice.WithNames,
            ReportNotesInPdf.WithoutNames => ReportNotesChoice.WithoutNames,
            ReportNotesInPdf.None => ReportNotesChoice.None,
        };
#pragma warning restore CS8524

        internal static GraphQLException InvalidRequestSaying(string message)
            => new(ErrorBuilder.New().SetMessage(message).SetCode(InvalidRequest).Build());

        private static ReportPayload Answer(ReportOutcome<ReportRead> outcome, ReportOwner owner, IReportQueries queries)
        {
            var earliestStart = ReportRefusalCodes.NamesEarliestStart(outcome.Code) ? queries.Templates(owner).Value?.EarliestStart : null;
            return ReportPayload.Of(outcome, owner, queries, earliestStart);
        }

        private static async Task<T> UnlessChangedMeanwhile<T>(Func<Task<T>> change, T changedMeanwhile)
        {
            try
            {
                return await change();
            }
            catch (DbUpdateConcurrencyException)
            {
                return changedMeanwhile;
            }
        }
    }
}
