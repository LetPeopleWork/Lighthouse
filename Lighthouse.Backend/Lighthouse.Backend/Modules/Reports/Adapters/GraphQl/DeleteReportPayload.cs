namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>No refusal means the report is gone.</summary>
    public sealed record DeleteReportPayload(ReportRefusal? Refusal);
}
