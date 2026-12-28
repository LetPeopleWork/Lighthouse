using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/teams/{teamId:int}/refinement")]
    [Route("api/latest/teams/{teamId:int}/refinement")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
#pragma warning disable S6960 // The view and the log of one item are one resource under one route and one permission; the rule reads the two ports as two jobs.
    public class RefinementController(IUnitReader units, IConnectionReader connections, IRefinementViewQuery refinementViewQuery, ISizingLogQuery sizingLogQuery) : ControllerBase
#pragma warning restore S6960
    {
        public const string VoterKeyHeader = "X-Lighthouse-Voter-Key";

        [HttpGet]
        public ActionResult<RefinementViewDto> GetRefinement(int teamId, [FromHeader(Name = VoterKeyHeader)] string? voterKey)
        {
            var view = refinementViewQuery.ForStoredTeam(units, connections, teamId, voterKey);
            if (view is null)
            {
                return NotFound();
            }

            return Ok(new RefinementViewDto(view));
        }

        [HttpGet("work-items/{workItemReference}/log")]
        public ActionResult<SizingLogDto> GetLog(int teamId, string workItemReference, [FromHeader(Name = VoterKeyHeader)] string? voterKey)
        {
            var log = sizingLogQuery.LogOf(teamId, WorkItemRouteReference.From(workItemReference), voterKey);
            if (log is null)
            {
                return NotFound();
            }

            return Ok(new SizingLogDto(log));
        }
    }
}
