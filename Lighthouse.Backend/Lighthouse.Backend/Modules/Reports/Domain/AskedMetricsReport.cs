namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>What a caller asks a metrics report to show. Nothing of it is judged yet, and a member that is null was not named.</summary>
    public sealed record AskedMetricsReport(int? DaysBack, IReadOnlyList<AskedMetricsSection>? Sections);
}
