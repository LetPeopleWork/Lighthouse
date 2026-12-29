namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record ReportEditInput(string Name, IReadOnlyList<string> ShownMetricKeys, Guid ConcurrencyToken, ReportEditThenAndNowInput? ThenAndNow, IReadOnlyList<ReportSectionInput>? Sections, ReportNotesInPdf? NotesInPdf, MetricsReportEditInput? Metrics);
}
