namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>What a metrics report shows on the day it is read: the days it covers, both ends included, and its charts in their order.</summary>
    public sealed record MetricsReportContent(int DaysBack, DateOnly From, DateOnly To, IReadOnlyList<MetricsReportSection> Sections);
}
