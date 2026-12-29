namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// What creating or editing leaves on a report's row: the type's own payload, and the ids of what is shown. After an edit
    /// those also hold the stored ids this version does not know, which the editor was never shown.
    /// </summary>
    public sealed record StoredReportContent(string PayloadJson, IReadOnlyList<string> ShownIds);
}
