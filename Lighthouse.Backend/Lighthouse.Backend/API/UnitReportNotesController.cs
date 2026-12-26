using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models;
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
    /// <summary>
    /// The notes of a report of a unit on any level, named by the unit's level and number. A number no unit of that level
    /// has is a 404 before any note is read or written.
    /// </summary>
    [Route("api/v1/levels/{levelId:int}/units/{unitId:int}/reports/{reportId:int}/notes")]
    [Route("api/latest/levels/{levelId:int}/units/{unitId:int}/reports/{reportId:int}/notes")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamRead, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
    public class UnitReportNotesController(
        IReportNoteQueries queries,
        IReportNoteCommands commands,
        ICurrentUserProfileService profiles,
        IAuthModeResolver authModes,
        ILighthouseClock clock,
        IReportOwnerLookup owners) : ReportNotesControllerBase(queries, commands, profiles, authModes, clock)
    {
        [ReplacedByGraphQl]
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ReportNoteDto>>> GetNotes(int levelId, int unitId, int reportId)
            => OwnerOn(levelId, unitId) is { } owner ? await NotesOf(owner, reportId) : NotFound();

        [ReplacedByGraphQl]
        [HttpPost]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<ActionResult<ReportNoteDto>> AddReportNote(int levelId, int unitId, int reportId, [FromBody] ReportNoteRequest request)
            => OwnerOn(levelId, unitId) is { } owner ? await AddNote(owner, reportId, request) : NotFound();

        [ReplacedByGraphQl]
        [HttpPut("{noteId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<ActionResult<ReportNoteDto>> ChangeReportNote(int levelId, int unitId, int reportId, int noteId, [FromBody] ReportNoteRequest request)
            => OwnerOn(levelId, unitId) is { } owner ? await EditNote(owner, reportId, noteId, request) : NotFound();

        [ReplacedByGraphQl]
        [HttpDelete("{noteId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId")]
        public async Task<IActionResult> DeleteReportNote(int levelId, int unitId, int reportId, int noteId)
            => OwnerOn(levelId, unitId) is { } owner ? await DeleteNote(owner, reportId, noteId) : NotFound();

        private ReportOwner? OwnerOn(int levelId, int unitId) => owners.OnLevel(LevelId.FromNumber(levelId), unitId);
    }
}
