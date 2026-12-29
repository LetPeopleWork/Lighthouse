using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// Shares the forecast routes with ForecastController but stands on its own, so the check takes only the
    /// two collaborators it reads through and none of the forecast controller's writers.
    /// </summary>
    [Route("api/v1/forecast")]
    [Route("api/latest/forecast")]
    [ApiController]
    public class ForecastRealityCheckController(
        IForecastRealityCheckService realityCheckService,
        IUnitReader unitReader)
        : ControllerBase
    {
        [HttpPost("reality-check/{teamId:int}")]
        [ReplacedByGraphQl]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public ActionResult<RealityCheckResultDto> RunRealityCheck(int teamId, [FromBody] RealityCheckInputDto input)
        {
            return this.GetTeamByIdAnExecuteAction(unitReader, teamId, leafUnit =>
                realityCheckService.Run(leafUnit, ThroughputFilterOverride.ToFilterMode(input.ApplyFilterOverride)));
        }
    }
}
