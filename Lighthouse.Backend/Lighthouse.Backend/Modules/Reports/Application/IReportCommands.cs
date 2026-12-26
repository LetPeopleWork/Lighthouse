using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>What an editor may change on a report, with the concurrency token of the version they read.</summary>
    public sealed record ReportEdit(string Name, IReadOnlyList<string> ShownMetricKeys, Guid ConcurrencyToken, int? RequestedNowLengthDays)
    {
        public ReportLayoutChoice Layout { get; init; } = ReportLayoutChoice.NotNamed;
    }

    public interface IReportCommands
    {
        Task<ReportOutcome<ReportRead>> Create(ReportOwner owner, NewReport request) => Create(owner, request, ReportLayoutChoice.NotNamed);

        Task<ReportOutcome<ReportRead>> Create(ReportOwner owner, NewReport request, ReportLayoutChoice layout);

        Task<ReportOutcome<ReportRead>> Edit(ReportOwner owner, int reportId, ReportEdit edit);

        Task<ReportOutcomeStatus> Delete(ReportOwner owner, int reportId);
    }
}
