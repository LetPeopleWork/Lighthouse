using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public interface IReportQueries
    {
        ReportOutcome<ReportTemplatesRead> Templates(ReportOwner owner);

        ReportOutcome<ReportList> List(ReportOwner owner);

        ReportOutcome<ReportCreation> Creation(ReportOwner owner);

        ReportOutcome<ReportsAcrossOwners> ListAcross(IReadOnlyCollection<ReportOwner> readable);

        ReportOutcome<ReportCreationOptions> CreationOptions(IReadOnlyCollection<ReportOwner> readable);

        ReportOutcome<ReportRead> Get(ReportOwner owner, int reportId);

        /// <summary>The type of a stored report, also one this version does not know; null when the owner holds no such report.</summary>
        string? TemplateKeyOf(ReportOwner owner, int reportId);

        /// <summary>How the report is put together, read from its row alone and without working out a number.</summary>
        ReportOutcome<ReportLayout> Layout(ReportOwner owner, int reportId);

        /// <summary>Every section a type of report can show; none for a type this version does not know.</summary>
        IReadOnlyList<OfferedSection> OfferedSections(string templateKey);

        /// <summary>The charts a type of report can hold for a unit of this level; none for a type without charts or one this version does not know.</summary>
        IReadOnlyList<string> ChartKeys(string templateKey, LevelRole role);
    }
}
