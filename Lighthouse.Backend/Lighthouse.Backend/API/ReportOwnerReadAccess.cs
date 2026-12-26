using System.Security.Claims;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.API
{
    /// <summary>The caller's right to read a unit's reports, bound to one request.</summary>
    public sealed class ReportOwnerReadAccess(IRbacAdministrationService rbacAdministrationService, ClaimsPrincipal caller) : IReportOwnerReadAccess
    {
        public Task<IReadOnlyList<int>> ReadableLeafUnits(IReadOnlyList<int> numbers, CancellationToken cancellationToken)
            => rbacAdministrationService.GetReadableTeamIdsAsync(caller, numbers, cancellationToken);

        public Task<IReadOnlyList<int>> ReadableUpperUnits(IReadOnlyList<int> numbers, CancellationToken cancellationToken)
            => rbacAdministrationService.GetReadableUpperUnitIdsAsync(caller, numbers, cancellationToken);
    }
}
