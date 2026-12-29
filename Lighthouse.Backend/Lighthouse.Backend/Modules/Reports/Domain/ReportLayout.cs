namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>How a report is put together: every section this version knows, hidden ones too, in the report's order.</summary>
    public sealed record ReportLayout(IReadOnlyList<ReportSection> Sections)
    {
        public static ReportLayout Empty { get; } = new([]);

        /// <summary>What the report's PDF prints of its notes. A type of report leaves it alone: it is set the same way for all of them.</summary>
        public ReportNotesChoice NotesInPdf { get; init; } = ReportNotesChoice.None;

        /// <summary>The days and charts of a metrics report; null for every other type.</summary>
        public MetricsReportContent? Metrics { get; init; }
    }
}
