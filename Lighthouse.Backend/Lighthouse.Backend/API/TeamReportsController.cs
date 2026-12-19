using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/teams/{teamId:int}/reports")]
    [Route("api/latest/teams/{teamId:int}/reports")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
    public class TeamReportsController(IReportQueries queries, IReportCommands commands) : ReportsControllerBase(queries, commands)
    {
        [ReplacedByUnitRoute]
        [HttpGet("templates")]
        public ActionResult<ReportTemplatesRead> GetTemplates(int teamId) => TemplatesOf(new ReportOwner(UnitId.ForTeam(teamId)));

        [ReplacedByUnitRoute]
        [HttpGet]
        public ActionResult<ReportList> GetReports(int teamId) => ReportsOf(new ReportOwner(UnitId.ForTeam(teamId)));

        [ReplacedByUnitRoute]
        [HttpGet("{reportId:int}")]
        public ActionResult<ReportRead> GetReport(int teamId, int reportId) => ReportOf(new ReportOwner(UnitId.ForTeam(teamId)), reportId);

        [ReplacedByUnitRoute]
        [HttpPost]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public Task<ActionResult<ReportRead>> CreateReport(int teamId, [FromBody] NewReportRequest request) => Create(new ReportOwner(UnitId.ForTeam(teamId)), request);

        [ReplacedByUnitRoute]
        [HttpPut("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public Task<ActionResult<ReportRead>> EditReport(int teamId, int reportId, [FromBody] ReportEditRequest request) => Edit(new ReportOwner(UnitId.ForTeam(teamId)), reportId, request);

        [ReplacedByUnitRoute]
        [HttpDelete("{reportId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public Task<IActionResult> DeleteReport(int teamId, int reportId) => Delete(new ReportOwner(UnitId.ForTeam(teamId)), reportId);
    }
}
