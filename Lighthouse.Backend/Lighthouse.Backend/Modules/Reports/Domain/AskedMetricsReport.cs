namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>What a caller asks a metrics report to show. Nothing of it is judged yet.</summary>
    public sealed record AskedMetricsReport(int DaysBack, IReadOnlyList<AskedMetricsSection> Sections);
}
