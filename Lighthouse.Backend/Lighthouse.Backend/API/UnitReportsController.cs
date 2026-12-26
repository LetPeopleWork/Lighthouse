using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// The reports of a unit on any level, named by its level and its number. A number no unit of that level has is a 404
    /// before any report is read or written, so a route never answers for a unit with the same number on another level.
    /// </summary>
    [Route("api/v1/levels/{levelId:int}/units/{unitId:int}/reports")]
    [Route("api/latest/levels/{levelId:int}/units/{unitId:int}/reports")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamRead, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
    public class UnitReportsController(IReportQueries queries, IReportCommands commands, IReportOwnerLookup owners) : ReportsControllerBase(queries, commands)
    {
        [ReplacedByGraphQl]
        [HttpGet("templates")]
        public ActionResult<ReportTemplatesRead> GetTemplates(int levelId, int unitId)
            => OwnerOn(levelId, unitId) is { } owner ? TemplatesOf(owner) : NotFound();

        [ReplacedByGraphQl]
        [HttpGet]
        public ActionResult<ReportList> GetReports(int levelId, int unitId)
            => OwnerOn(levelId, unitId) is { } owner ? ReportsOf(owner) : NotFound();

        [ReplacedByGraphQl]
        [HttpGet("{reportId:int}")]
        public ActionResult<ReportRead> GetReport(int levelId, int unitId, int reportId)
            => OwnerOn(levelId, unitId) is { } owner ? ReportOf(owner, reportId) : NotFound();

        [ReplacedByGraphQl]
        [HttpPost]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<ActionResult<ReportRead>> CreateReport(int levelId, int unitId, [FromBody] NewReportRequest request)
            => OwnerOn(levelId, unitId) is { } owner ? await Create(owner, request) : NotFound();

        [ReplacedByGraphQl]
        [HttpPut("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<ActionResult<ReportRead>> EditReport(int levelId, int unitId, int reportId, [FromBody] ReportEditRequest request)
            => OwnerOn(levelId, unitId) is { } owner ? await Edit(owner, reportId, request) : NotFound();

        [ReplacedByGraphQl]
        [HttpDelete("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<IActionResult> DeleteReport(int levelId, int unitId, int reportId)
            => OwnerOn(levelId, unitId) is { } owner ? await Delete(owner, reportId) : NotFound();

        private ReportOwner? OwnerOn(int levelId, int unitId) => owners.OnLevel(LevelId.FromNumber(levelId), unitId);
    }
}
