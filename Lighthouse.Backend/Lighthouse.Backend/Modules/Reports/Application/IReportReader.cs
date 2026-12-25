using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public interface IReportReader
    {
        Report? GetForOwner(ReportOwner owner, int reportId);

        IReadOnlyList<Report> ListForOwner(ReportOwner owner);

        int CountOfTemplate(ReportOwner owner, string templateKey);

        IReadOnlyList<Report> ListForOwners(IReadOnlyCollection<ReportOwner> owners);

        /// <summary>The Team or Portfolio the report belongs to, or null when no such report is stored.</summary>
        ReportOwner? OwnerOf(int reportId);
    }
}
