using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public interface IReportCallerRights
    {
        /// <summary>Who is writing a note in this request.</summary>
        Task<ReportNoteCaller> NoteCaller(CancellationToken cancellationToken);

        /// <summary>The units whose reports whoever asks may read.</summary>
        Task<IReadOnlyCollection<ReportOwner>> ReadableOwners(CancellationToken cancellationToken);

        /// <summary>Whether whoever asks may change a unit's reports.</summary>
        IReportOwnerWriteAccess OwnerWriteAccess();
    }
}
