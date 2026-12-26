using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public interface IReportBulkCommands
    {
        const string UnitsNamedWrongly = "A run names at least one owner, and every owner needs a known kind and its id.";

        /// <summary>Creates the same report for each owner, one after another in the order given, and answers every owner.</summary>
        Task<IReadOnlyList<ReportOwnerOutcome>> CreateForEach(IReadOnlyList<ReportOwner> owners, NewReport request, IReportOwnerWriteAccess writeAccess)
            => CreateForEach(owners, request, ReportLayoutChoice.NotNamed, writeAccess);

        /// <summary>The same with one choice of sections for every owner.</summary>
        Task<IReadOnlyList<ReportOwnerOutcome>> CreateForEach(IReadOnlyList<ReportOwner> owners, NewReport request, ReportLayoutChoice layout, IReportOwnerWriteAccess writeAccess);
    }
}
