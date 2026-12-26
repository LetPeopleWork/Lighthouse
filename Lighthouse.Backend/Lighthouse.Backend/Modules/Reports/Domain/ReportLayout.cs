namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>How a report is put together: every section this version knows, hidden ones too, in the report's order.</summary>
    public sealed record ReportLayout(IReadOnlyList<ReportSection> Sections)
    {
        public static ReportLayout Empty { get; } = new([]);
    }
}
