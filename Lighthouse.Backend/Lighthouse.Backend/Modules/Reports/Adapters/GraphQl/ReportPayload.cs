using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One report, or why it is not given: never both, and never neither.</summary>
    public sealed record ReportPayload
    {
        private ReportPayload(ReportDetails? report, ReportRefusal? refusal)
        {
            Report = report;
            Refusal = refusal;
        }

        public ReportDetails? Report { get; }

        public ReportRefusal? Refusal { get; }

        public static ReportPayload Refused(ReportRefusal refusal) => new(null, refusal);

        public static ReportPayload Of(ReportOutcome<ReportRead> outcome, UnitId unit, DateOnly? earliestStart = null)
            => outcome.Value is { } read
                ? new(ReportDetails.Of(read, unit), null)
                : new(null, ReportRefusal.Of(outcome.Code, earliestStart));
    }
}
