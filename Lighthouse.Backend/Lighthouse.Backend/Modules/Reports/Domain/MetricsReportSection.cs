namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>One chart in a report. The same chart can be there twice, so its place has an id of its own.</summary>
    public sealed record MetricsReportSection(string Id, string Chart);
}
