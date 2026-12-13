using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>Kept so the deprecated routes of the Teams still answer: every request is handed to the units controller.</summary>
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    public class TeamsController(UnitsController units) : ControllerBase
    {
        [ReplacedByUnitRoute]
        [CheckedInHandler("Returns only the Teams, and the Portfolios they work for, that the caller may read.")]
        [HttpGet]
        public async Task<IEnumerable<TeamDto>> GetTeams()
            => await units.Serving(this).Leaf.All();

        [HttpPost("update-all")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> UpdateAllTeams(CancellationToken cancellationToken)
            => await units.Serving(this).Leaf.RefreshAll(cancellationToken);

        [ReplacedByUnitRoute]
        [HttpPost]
        [LicenseGuard(CheckTeamConstraint = true, TeamLimitOverride = 2)]
        [RbacGuard(RbacGuardRequirement.CanCreateTeam)]
        public async Task<ActionResult<TeamSettingDto>> CreateTeam(TeamSettingDto teamSetting, CancellationToken cancellationToken = default)
            => await units.Serving(this).Leaf.Create(teamSetting, cancellationToken);

        [HttpPost("validate")]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public async Task<ActionResult<object>> ValidateTeamSettings(TeamSettingDto teamSettingDto, CancellationToken cancellationToken = default)
            => await units.Serving(this).Leaf.Validate(teamSettingDto, cancellationToken);
    }
}
