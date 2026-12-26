using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public interface IReportCallerRights
    {
        /// <summary>The units whose reports whoever asks may read.</summary>
        Task<IReadOnlyCollection<ReportOwner>> ReadableOwners(CancellationToken cancellationToken);

        /// <summary>Whether whoever asks may change a unit's reports.</summary>
        IReportOwnerWriteAccess OwnerWriteAccess();
    }
}
