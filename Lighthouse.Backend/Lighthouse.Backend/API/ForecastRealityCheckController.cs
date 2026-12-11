using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// Shares the forecast routes with ForecastController but stands on its own, so the check takes only the
    /// three collaborators it reads through and none of the forecast controller's writers.
    /// </summary>
    [Route("api/v1/forecast")]
    [Route("api/latest/forecast")]
    [ApiController]
    public class ForecastRealityCheckController(
        IForecastRealityCheckService realityCheckService,
        IUnitReader unitReader,
        IForecastThroughput forecastThroughput,
        ILeafCapacityStore leafCapacityStore,
        ILogger<ForecastRealityCheckController> logger)
        : ControllerBase
    {
        [HttpPost("reality-check/{teamId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public ActionResult<RealityCheckResultDto> RunRealityCheck(int teamId, [FromBody] RealityCheckInputDto input)
        {
            return this.GetTeamByIdAnExecuteAction(unitReader, teamId, team =>
            {
                var filterOverride = DescribeFilterOverride(input.ApplyFilterOverride);
                logger.LogInformation("Reality check run for Team {TeamId} (filter override: {FilterOverride:l})", team.Id, filterOverride);

                var mode = ThroughputFilterOverride.ToFilterMode(input.ApplyFilterOverride);
                var result = realityCheckService.Run(team, leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id)), mode);
                var status = forecastThroughput.StatusOf(team, mode);

                return result with { FilterApplied = status.FilterApplied, ExcludedSummary = status.ExcludedSummary };
            });
        }

        private static string DescribeFilterOverride(bool? applyFilterOverride) => applyFilterOverride switch
        {
            true => "on",
            false => "off",
            null => "none",
        };
    }
}
