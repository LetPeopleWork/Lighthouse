namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record MetricsReportInput(int DaysBack, IReadOnlyList<MetricsReportSectionInput> Sections);
}
