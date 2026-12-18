using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/reports")]
    [Route("api/latest/reports")]
    [ApiController]
    public class ReportsController(IReportQueries queries, IReportOwnerLookup owners, IReportBulkCommands bulkCommands, IReportBulkRemover bulkRemover, IRbacAdministrationService rbacAdministrationService) : ControllerBase
    {
        [CheckedInHandler("Lists only the reports of Teams and Portfolios the caller may read.")]
        [HttpGet]
        public async Task<ActionResult<ReportsAcrossOwners>> GetReports()
            => Ok(queries.ListAcross(await ReadableOwners()).Value);

        [CheckedInHandler("Offers only the Teams and Portfolios the caller may read.")]
        [HttpGet("creation-options")]
        public async Task<ActionResult<ReportCreationOptions>> GetCreationOptions()
            => Ok(queries.CreationOptions(await ReadableOwners()).Value);

        private async Task<IReadOnlyCollection<ReportOwner>> ReadableOwners()
        {
            var everyOwner = owners.All();
            var leafUnitIds = everyOwner.Where(row => !row.Owner.Unit.IsUpper).Select(row => row.Owner.Id).ToArray();
            var upperUnitIds = everyOwner.Where(row => row.Owner.Unit.IsUpper).Select(row => row.Owner.Id).ToArray();

            var readableLeafUnitIds = (await rbacAdministrationService.GetReadableTeamIdsAsync(User, leafUnitIds, HttpContext.RequestAborted)).ToHashSet();
            var readableUpperUnitIds = (await rbacAdministrationService.GetReadableUpperUnitIdsAsync(User, upperUnitIds, HttpContext.RequestAborted)).ToHashSet();

            return [.. everyOwner
                .Select(row => row.Owner)
                .Where(owner => owner.Unit.IsUpper ? readableUpperUnitIds.Contains(owner.Id) : readableLeafUnitIds.Contains(owner.Id))];
        }

        [CheckedInHandler("Write access is checked for each Team or Portfolio named, and one the caller may not change is refused.")]
        [HttpPost("bulk")]
        [LicenseGuard(RequirePremium = true)]
        public async Task<ActionResult<ReportBulkCreation>> CreateForEach([FromBody] NewReportsForOwnersRequest request)
        {
            if (request.ToNewReport() is not NewReport newReport)
            {
                return ValidationProblem(NewReportRequest.ThenAndNowIncomplete);
            }

            if (OwnersOf(request) is not { Count: > 0 } asked)
            {
                return ValidationProblem("A run names at least one owner, and every owner needs a known kind and its id.");
            }

            if (asked.Count > ReportBulkRun.MostPerRun)
            {
                return ValidationProblem($"A run holds at most {ReportBulkRun.MostPerRun} Teams and Portfolios.");
            }

            var outcomes = await bulkCommands.CreateForEach(asked, newReport, new ReportOwnerWriteAccess(rbacAdministrationService, User));
            return Ok(new ReportBulkCreation(outcomes));
        }

        [CheckedInHandler("Write access is checked for the Team or Portfolio that owns each report named, and a report the caller may not change is refused.")]
        [HttpPost("bulk-removal")]
        public async Task<ActionResult<ReportBulkRemoval>> RemoveEach([FromBody] ReportRemovalRequest request)
        {
            if (request.ReportIds is not { Count: > 0 } asked)
            {
                return ValidationProblem("A removal names at least one report.");
            }

            if (asked.Count > ReportBulkRun.MostPerRun)
            {
                return ValidationProblem($"A removal holds at most {ReportBulkRun.MostPerRun} reports.");
            }

            var outcomes = await bulkRemover.RemoveEach(asked, new ReportOwnerWriteAccess(rbacAdministrationService, User));
            return Ok(new ReportBulkRemoval(outcomes));
        }

        /// <summary>
        /// The owners asked for, each once at the place it was first named, so the ceiling counts distinct owners;
        /// null when one lacks its id, or names neither its level nor a kind that is Team or Portfolio.
        /// </summary>
        private List<ReportOwner>? OwnersOf(NewReportsForOwnersRequest request)
        {
            var asked = new List<ReportOwner>();
            foreach (var owner in request.Owners ?? [])
            {
                if (OwnerNamedBy(owner) is not { } named)
                {
                    return null;
                }

                asked.Add(named);
            }

            return [.. asked.Distinct()];
        }

        // An older client names the owner by its kind alone: Team is the leaf unit, Portfolio the upper unit with that number.
        private ReportOwner? OwnerNamedBy(ReportOwnerRequest owner)
        {
#pragma warning disable CS0618 // Older clients still name the owner by its kind, so the request still reads it.
            return owner switch
            {
                { OwnerId: not int } => null,
                { OwnerLevel: int level, OwnerId: int id } => new ReportOwner(new UnitId(LevelId.FromNumber(level), id)),
                { OwnerKind: ReportOwnerKind.Team, OwnerId: int id } => new ReportOwner(UnitId.ForTeam(id)),
                { OwnerKind: ReportOwnerKind.Portfolio, OwnerId: int id } => owners.UpperUnitNumbered(id),
                _ => null,
            };
#pragma warning restore CS0618
        }
    }
}
