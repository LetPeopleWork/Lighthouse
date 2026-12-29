namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>A section of the report by its id, or a new one, which has none yet.</summary>
    public sealed record MetricsReportSectionEditInput(string? Id, string Chart);
}
