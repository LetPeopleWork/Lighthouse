namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>Whether the PDF of a report prints its notes, and with the names of those who wrote them.</summary>
    public enum ReportNotesInPdf
    {
        None,
        WithNames,
        WithoutNames,
    }
}
