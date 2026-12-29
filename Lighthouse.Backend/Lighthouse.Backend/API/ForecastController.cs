using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    public class ForecastController(
        IForecastUpdater forecastUpdater,
        ManualForecasts manualForecasts,
        NewItemForecasts newItemForecasts,
        IHowManySimulation howManySimulation,
        IUnitReader unitReader,
        IFeatureWorkReader featureWork,
        IUnitThroughput unitThroughput,
        IBlackoutPeriodService blackoutPeriodService,
        ILighthouseClock clock,
        IForecastInputFingerprintStore fingerprintStore,
        IForecastThroughput forecastThroughput)
        : ControllerBase
    {
        /// <summary>
        /// Accepted rather than OK, and only for a portfolio that is really there. A forecast runs in the
        /// background, so the most this can honestly say is that one is now queued and nothing will hold it
        /// back - saying it is done would be a claim about a simulation that has not started, and saying it
        /// about a portfolio that does not exist would be a claim about a run that will never happen.
        /// </summary>
        [HttpPost("update/{id:int}")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "id")]
        public async Task<ActionResult> UpdateForecastForProject(int id, CancellationToken cancellationToken)
        {
            if (unitReader.FindUpperUnit(id) is not { } upperUnit)
            {
                return NotFound();
            }

            await fingerprintStore.Invalidate([UnitId.Of(upperUnit)], cancellationToken);
            forecastUpdater.TriggerImmediateUpdate(id);

            return Accepted();
        }

        /// <summary>
        /// Answers with the number of forecasts queued rather than a bare success, because a team can work
        /// on nothing that is forecast at all, and telling that operator it worked leaves them watching for
        /// a change that was never going to come.
        /// </summary>
        [HttpPost("update-portfolios-for-team/{teamId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<int>> UpdateForecastsForUpperUnitsOfLeafUnit(int teamId, CancellationToken cancellationToken)
        {
            if (!unitReader.Exists(UnitId.ForTeam(teamId)))
            {
                return NotFound();
            }

            var upperUnitIds = featureWork.GetPortfolioIdsForTeam(teamId);
            await fingerprintStore.Invalidate([.. upperUnitIds.Select(unitReader.FindUpperUnit).OfType<Portfolio>().Select(UnitId.Of)], cancellationToken);

            foreach (var upperUnitId in upperUnitIds)
            {
                forecastUpdater.TriggerImmediateUpdate(upperUnitId);
            }

            return Accepted(upperUnitIds.Count);
        }

        [HttpPost("itemprediction/{id:int}")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "id")]
        public ActionResult<ManualForecastDto> RunItemCreationPrediction(int id, [FromBody] ItemCreationPredictionInputDto input)
        {
            return this.GetTeamByIdAnExecuteAction(unitReader, id, leafUnit =>
            {
                // Whole days between two points in time, not between their days: a script that sends times of day is
                // answered for as many days as before.
                var historyFrom = DateOnly.FromDateTime(input.StartDate);
                var historyTo = historyFrom.AddDays((input.EndDate - input.StartDate).Days);

                var itemCounts = newItemForecasts.Of(leafUnit, historyFrom, historyTo, DateOnly.FromDateTime(input.TargetDate), input.WorkItemTypes);

                var newItemForecast = new ManualForecastDto(0, input.TargetDate);
                newItemForecast.HowManyForecasts.AddRange(itemCounts.Select(ToDto));

                return newItemForecast;
            });
        }

        [HttpPost("manual/{id:int}")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "id")]
        public async Task<ActionResult<ManualForecastDto>> RunManualForecastAsync(int id, [FromBody] ManualForecastInputDto input)
        {
            return await this.GetTeamByIdAnExecuteAction(unitReader, id, async leafUnit =>
            {
                DateOnly? targetDay = input.TargetDate is { } target ? DateOnly.FromDateTime(target) : null;
                var forecast = await manualForecasts.Of(leafUnit, input.RemainingItems, targetDay, ThroughputFilterOverride.ToFilterMode(input.ApplyFilterOverride));

                var manualForecast = new ManualForecastDto(input.RemainingItems ?? 0, input.TargetDate)
                {
                    Likelihood = forecast.Likelihood,
                    FilterApplied = forecast.FilterApplied,
                    ExcludedSummary = forecast.ExcludedSummary,
                    HasSufficientData = forecast.HasSufficientData,
                };
                manualForecast.WhenForecasts.AddRange(forecast.Dates.Select(date => new WhenForecastDto(date)));
                manualForecast.HowManyForecasts.AddRange(forecast.ItemCounts.Select(ToDto));

                return manualForecast;
            });
        }

        private static ForecastDto ToDto(ItemCountForecast itemCount) => new() { Probability = itemCount.Percentile, Value = itemCount.Count };

        private static string? ValidateBacktestInput(BacktestInputDto input, DateOnly today)
        {
            var minStartDate = today.AddDays(-14);
            if (input.StartDate > minStartDate)
            {
                return "StartDate must be at least 14 days in the past.";
            }

            if (input.EndDate.DayNumber - input.StartDate.DayNumber < 14)
            {
                return "EndDate must be at least 14 days after StartDate.";
            }

            if (input.HistoricalEndDate > input.StartDate)
            {
                return "HistoricalEndDate must not be after StartDate.";
            }

            if (input.HistoricalStartDate >= input.HistoricalEndDate)
            {
                return "HistoricalStartDate must be before HistoricalEndDate.";
            }

            return null;
        }

        [HttpPost("backtest/{teamId:int}")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public ActionResult<BacktestResultDto> RunBacktest(int teamId, [FromBody] BacktestInputDto input)
        {
            var validationError = ValidateBacktestInput(input, clock.Today);
            if (validationError != null)
            {
                return BadRequest(validationError);
            }

            return this.GetTeamByIdAnExecuteAction(unitReader, teamId, team =>
            {
                var mode = ThroughputFilterOverride.ToFilterMode(input.ApplyFilterOverride);
                var historyStart = input.HistoricalStartDate.ToDateTime(TimeOnly.MinValue);
                var historyEnd = input.HistoricalEndDate.ToDateTime(TimeOnly.MinValue);
                var historicalThroughput = unitThroughput.WithoutBlackoutDays(team, historyStart, historyEnd, mode);

                var periodStart = input.StartDate.ToDateTime(TimeOnly.MinValue);
                var periodEnd = input.EndDate.ToDateTime(TimeOnly.MinValue);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(periodStart, periodEnd);
                var forecastDays = blackoutPeriods.CountWorkingDays(periodStart, periodEnd);

                var howManyForecast = howManySimulation.HowMany(historicalThroughput, forecastDays);

                var actualThroughput = unitThroughput.Of(team, periodStart, periodEnd, mode);

                var status = forecastThroughput.StatusOf(team, mode);

                var result = new BacktestResultDto(input.StartDate, input.EndDate, input.HistoricalStartDate, input.HistoricalEndDate)
                {
                    ActualThroughput = actualThroughput.Total,
                    FilterApplied = status.FilterApplied,
                    ExcludedSummary = status.ExcludedSummary,
                };

                result.Percentiles.AddRange(howManyForecast.CreateForecastDtos(50, 70, 85, 95));

                return result;
            });
        }

        public class ManualForecastInputDto
        {
            public int? RemainingItems { get; set; }

            public DateTime? TargetDate { get; set; }

            public bool? ApplyFilterOverride { get; set; }
        }

        public class ItemCreationPredictionInputDto
        {
            [JsonRequired]
            public DateTime StartDate { get; set; }

            [JsonRequired]
            public DateTime EndDate { get; set; }

            [JsonRequired]
            public DateTime TargetDate { get; set; }

            [JsonRequired]
            public string[] WorkItemTypes { get; set; } = [];
        }
    }
}
