using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// The deprecated routes of the Features list of a Portfolio or a Team: each is answered by the items route of the unit
    /// controller, which says what the list holds.
    /// </summary>
    [Route("api/v1")]
    [Route("api/latest")]
    [ApiController]
    public class FeatureListController(UnitController units) : ControllerBase
    {
        [ReplacedByUnitRoute]
        [HttpGet("portfolios/{portfolioId:int}/feature-list")]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<FeatureListDto>> ForPortfolio(int portfolioId)
            => await units.Serving(this).Items(LevelId.Portfolio.ToNumber(), portfolioId);

        [ReplacedByUnitRoute]
        [HttpGet("teams/{teamId:int}/feature-list")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<FeatureListDto>> ForTeam(int teamId)
            => await units.Serving(this).Items(LevelId.Team.ToNumber(), teamId);
    }
}
