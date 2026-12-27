namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>One section of a report with the numbers it shows, in the metric's own order.</summary>
    public sealed record ReportSection(string Id, IReadOnlyList<string> Numbers);
}
