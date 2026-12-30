namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>A section of the report by its id, or a new one, which has none yet. A title or settings not named stay.</summary>
    public sealed record MetricsReportSectionEditInput(string? Id, string Chart, string? Title = null, MetricsReportChartSettingsInput? Settings = null);
}
