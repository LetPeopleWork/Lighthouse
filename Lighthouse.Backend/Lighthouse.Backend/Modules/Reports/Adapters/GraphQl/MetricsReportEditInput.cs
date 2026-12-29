namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>A member that is not named is not changed.</summary>
    public sealed record MetricsReportEditInput(int? DaysBack, IReadOnlyList<MetricsReportSectionEditInput>? Sections);
}
