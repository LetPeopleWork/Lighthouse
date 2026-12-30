namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// One chart in a report. The same chart can be there twice, so its place has an id of its own. Without a title it goes
    /// by the chart's name.
    /// </summary>
    public sealed record MetricsReportSection(string Id, string Chart, string? Title = null, MetricsReportChartSettings? Settings = null, bool ShowChart = true, MetricsReportList? List = null);
}
