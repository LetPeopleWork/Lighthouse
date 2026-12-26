using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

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

        public static ReportPayload Of(ReportOutcome<ReportRead> outcome, ReportOwner owner, IReportQueries queries, DateOnly? earliestStart = null)
            => outcome.Value is { } read
                ? new(ReportDetails.Of(read, owner.Unit, new Lazy<ReportLayout>(() => LayoutOf(owner, read.Id, queries))), null)
                : new(null, ReportRefusal.Of(outcome.Code, earliestStart));

        // Read only when somebody asks for it. A report deleted since it was read has no sections left to name.
        private static ReportLayout LayoutOf(ReportOwner owner, int id, IReportQueries queries)
            => queries.Layout(owner, id).Value ?? ReportLayout.Empty;
    }
}
