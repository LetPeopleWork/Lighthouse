using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.API
{
    /// <summary>Which units' reports whoever asks may read and change.</summary>
    public sealed class ReportCallerRights(RequestCaller request, IReportOwnerLookup owners, IRbacAdministrationService rbacAdministrationService, CallerReadsInTurn reads) : IReportCallerRights
    {
        private readonly Lock gate = new();

        private Task<IReadOnlyCollection<ReportOwner>>? readableOwners;

        // The list and the choices of the page ask at the same moment, and the units are looked up only once for both.
        public Task<IReadOnlyCollection<ReportOwner>> ReadableOwners(CancellationToken cancellationToken)
        {
            lock (gate)
            {
                return readableOwners ??= reads.Run(() => new ReadableReportOwners(owners, new ReportOwnerReadAccess(rbacAdministrationService, request.Principal)).All(cancellationToken), cancellationToken);
            }
        }

        public IReportOwnerWriteAccess OwnerWriteAccess() => new ReportOwnerWriteAccess(rbacAdministrationService, request.Principal);
    }
}
