namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record MetricsReportSectionInput(string Chart, string? Title = null, MetricsReportChartSettingsInput? Settings = null);
}
