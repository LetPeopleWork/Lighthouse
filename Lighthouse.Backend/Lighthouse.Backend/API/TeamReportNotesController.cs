using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/teams/{teamId:int}/reports/{reportId:int}/notes")]
    [Route("api/latest/teams/{teamId:int}/reports/{reportId:int}/notes")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
    public class TeamReportNotesController(
        IReportNoteQueries queries,
        IReportNoteCommands commands,
        ICurrentUserProfileService profiles,
        IAuthModeResolver authModes,
        ILighthouseClock clock) : ReportNotesControllerBase(queries, commands, profiles, authModes, clock)
    {
        [ReplacedByUnitRoute]
        [HttpGet]
        public Task<ActionResult<IReadOnlyList<ReportNoteDto>>> GetNotes(int teamId, int reportId) => NotesOf(new ReportOwner(UnitId.ForTeam(teamId)), reportId);

        [ReplacedByUnitRoute]
        [HttpPost]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public Task<ActionResult<ReportNoteDto>> AddReportNote(int teamId, int reportId, [FromBody] ReportNoteRequest request) => AddNote(new ReportOwner(UnitId.ForTeam(teamId)), reportId, request);

        [ReplacedByUnitRoute]
        [HttpPut("{noteId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public Task<ActionResult<ReportNoteDto>> ChangeReportNote(int teamId, int reportId, int noteId, [FromBody] ReportNoteRequest request) => EditNote(new ReportOwner(UnitId.ForTeam(teamId)), reportId, noteId, request);

        [ReplacedByUnitRoute]
        [HttpDelete("{noteId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public Task<IActionResult> DeleteReportNote(int teamId, int reportId, int noteId) => DeleteNote(new ReportOwner(UnitId.ForTeam(teamId)), reportId, noteId);
    }
}
