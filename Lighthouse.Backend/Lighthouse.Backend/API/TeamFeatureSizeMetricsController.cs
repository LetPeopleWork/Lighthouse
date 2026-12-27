using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// How big the Features a Team works on are, measured by the Team's own part of each one rather
    /// than by every Team's work under it.
    /// </summary>
    [Route("api/v1/teams/{teamId:int}/metrics")]
    [Route("api/latest/teams/{teamId:int}/metrics")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
    public class TeamFeatureSizeMetricsController(
        IUnitReader unitReader,
        IUnitSizeMetrics sizeMetrics,
        IBlackoutPeriodService blackoutPeriodService,
        IBlockedItemService blockedItemService,
        ILighthouseClock clock,
        IItemForecastReader itemForecasts,
        UnitsOpenToReaderLookup unitsOpenToReader) : ControllerBase
    {
        private const string StartDateMustBeBeforeEndDateErrorMessage = "Start date must be before end date.";

        [HttpGet("allFeaturesForSizeChart")]
        public async Task<ActionResult<TeamFeaturesDto>> GetAllFeaturesForSizeChart(int teamId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return await this.GetTeamByIdAnExecuteAction(unitReader, teamId, async team =>
            {
                var features = sizeMetrics.ForSizeChart(team, startDate, endDate).ToList();
                var openToReader = await unitsOpenToReader.AmongTheUnitsOf(User, features, HttpContext.RequestAborted);
                var forecasts = await itemForecasts.ForecastsOf([.. features.Select(f => f.Id)], ForecastParts.CompletionAndStarts);
                var forecastWindowStart = clock.TodayAsUtcMidnight;
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                    forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

                return TeamFeaturesDto.OpenTo(openToReader, features, f => new FeatureDto(f, forecasts[f.Id], clock, blackoutPeriods, f.UpperUnits.Any(p => blockedItemService.IsBlocked(f, p)), null, openToReader)
                {
                    Size = f.SizeFor(team.Id),
                });
            });
        }

        [HttpGet("sizePercentiles")]
        public ActionResult<IEnumerable<PercentileValue>> GetSizePercentiles(int teamId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetTeamByIdAnExecuteAction(unitReader, teamId, team =>
                sizeMetrics.Percentiles(team, startDate, endDate));
        }

        [HttpGet("featureSizePercentilesInfo")]
        public ActionResult<FeatureSizePercentilesInfoDto> GetFeatureSizePercentilesInfo(int teamId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetTeamByIdAnExecuteAction(unitReader, teamId, team =>
                sizeMetrics.PercentilesComparison(team, startDate, endDate));
        }
    }
}
