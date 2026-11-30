using Lighthouse.Backend.Models;
using System.Security.Claims;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// The caller's right to change an owner's reports, bound to one request. It takes no cancellation on purpose:
    /// a run carries on when the browser stops listening, so what was asked for still gets made.
    /// </summary>
    public sealed class ReportOwnerWriteAccess(IRbacAdministrationService rbacAdministrationService, ClaimsPrincipal caller) : IReportOwnerWriteAccess
    {
        public Task<bool> MayWriteAsync(ReportOwner owner)
            => owner.Unit.Role == LevelRole.Leaf
                ? rbacAdministrationService.CanWriteTeamAsync(caller, owner.Unit.Number)
                : rbacAdministrationService.CanWritePortfolioAsync(caller, owner.Unit.Number);
    }
}
