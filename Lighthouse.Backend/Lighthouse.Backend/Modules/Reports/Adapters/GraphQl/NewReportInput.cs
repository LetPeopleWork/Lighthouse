namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record NewReportInput(string TemplateKey, string Name, IReadOnlyList<string> ShownMetricKeys, NewThenAndNowInput? ThenAndNow, IReadOnlyList<ReportSectionInput>? Sections, ReportNotesInPdf? NotesInPdf, MetricsReportInput? Metrics);
}
