namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>One section of a report with the numbers it shows, in the metric's own order; none when the metric reads as a whole and offers no choice.</summary>
    public sealed record ReportSection(string Id, IReadOnlyList<string> Numbers)
    {
        public bool HasAChoice => Numbers.Count > 0;
    }
}
