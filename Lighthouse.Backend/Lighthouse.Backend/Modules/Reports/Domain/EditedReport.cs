namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>What an edit leaves on the report's row. The shown list also holds the stored metrics this version does not know, which the editor was never shown.</summary>
    public sealed record EditedReport(string PayloadJson, IReadOnlyList<string> ShownMetricKeys);
}
