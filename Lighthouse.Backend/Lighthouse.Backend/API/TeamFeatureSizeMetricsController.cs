using Lighthouse.Backend.API.Swagger;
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
    [ReplacedByGraphQl]
    public class TeamFeatureSizeMetricsController(
        IUnitReader unitReader,
        IUnitSizeMetrics sizeMetrics,
        IBlackoutPeriodService blackoutPeriodService,
        ILighthouseClock clock,
        IItemForecastReader itemForecasts,
        FeatureSizeReader featureSizes) : ControllerBase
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
                var sizes = await featureSizes.Of(team, startDate, endDate, User, HttpContext.RequestAborted);
                // The blackout days reach as far as the latest forecast of the chart, those of Features left out included.
                var forecasts = await itemForecasts.ForecastsOf([.. sizes.Items.Select(item => item.Feature.Id), .. sizes.LeftOut.Select(feature => feature.Id)], ForecastParts.CompletionAndStarts);
                var forecastWindowStart = clock.TodayAsUtcMidnight;
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                    forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

                return new TeamFeaturesDto(
                    [.. sizes.Items.Select(item => new FeatureDto(item.Feature, forecasts[item.Feature.Id], clock, blackoutPeriods, item.IsBlocked, null, sizes.OpenToReader)
                    {
                        Estimate = WorkItemEstimateDto.Of(item.Estimate),
                        Size = item.Size,
                    })],
                    sizes.LeftOut.Count);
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
