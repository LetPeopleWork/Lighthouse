using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>Kept so the deprecated routes of a Team still answer: every request is handed to the unit controller.</summary>
    [Route("api/v1/teams/{teamId:int}")]
    [Route("api/latest/teams/{teamId:int}")]
    [ApiController]
    public class TeamController(UnitController units) : ControllerBase
    {
        [ReplacedByUnitRoute]
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamDto>> GetTeam(int teamId)
            => await units.Serving(this).Leaf.Get(teamId);

        [ReplacedByUnitRoute]
        [HttpPost]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult> UpdateTeamData(int teamId, CancellationToken cancellationToken)
            => await units.Serving(this).Leaf.Refresh(teamId, cancellationToken);

        [ReplacedByUnitRoute]
        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.CanDeleteUnit)]
        public async Task<IActionResult> DeleteTeam(int teamId, CancellationToken cancellationToken)
            => await units.Serving(this).Leaf.Delete(teamId, cancellationToken);

        [ReplacedByUnitRoute]
        [HttpPut]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamSettingDto>> UpdateTeam(int teamId, TeamSettingDto teamSetting)
            => await units.Serving(this).Leaf.Save(teamId, teamSetting);

        [ReplacedByUnitRoute]
        [HttpGet("settings")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamSettingDto>> GetTeamSettings(int teamId)
            => await units.Serving(this).Leaf.Settings(teamId);

        [HttpGet("forecast-filter/schema")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public ActionResult<WorkItemRuleSchema> GetForecastFilterSchema(int teamId)
            => units.Serving(this).Leaf.GetForecastFilterSchema(teamId);
    }
}
