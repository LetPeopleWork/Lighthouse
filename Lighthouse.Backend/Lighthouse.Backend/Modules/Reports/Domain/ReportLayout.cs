namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>How a report is put together: every section this version knows, hidden ones too, in the report's order, and what its PDF prints of the notes.</summary>
    public sealed record ReportLayout(IReadOnlyList<ReportSection> Sections, ReportNotesChoice NotesInPdf)
    {
        public static ReportLayout Empty { get; } = new([], ReportNotesChoice.None);
    }
}
