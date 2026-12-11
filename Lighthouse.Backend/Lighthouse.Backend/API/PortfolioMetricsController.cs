using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/portfolios/{portfolioId:int}/metrics")]
    [Route("api/latest/portfolios/{portfolioId:int}/metrics")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
#pragma warning disable S107 // The percentiles-over-time read port (epic-5427) joins the existing metrics collaborators; grouping them into an aggregate purely to dodge the 7-param threshold would add indirection without a domain rationale (mirrors TeamMetricsController).
    public class PortfolioMetricsController(
        IUnitReader unitReader,
        IPortfolioMetricsService portfolioMetricsService,
        IBlackoutPeriodService blackoutPeriodService,
        IBlockedCountSnapshotRepository blockedCountSnapshotRepository,
        IBlockedItemService blockedItemService,
        IFeatureBlockedTransitionRepository featureBlockedTransitionRepository,
        IPercentilesOverTimeSeriesQuery percentilesOverTimeSeriesQuery,
        IProcessBehaviorSeriesQuery processBehaviorSeriesQuery,
        IWithinSleInfoQuery withinSleInfoQuery,
        IWithinSleOverTimeSeriesQuery withinSleOverTimeSeriesQuery,
        ILighthouseClock clock,
        ILogger<PortfolioMetricsController> logger,
        IItemForecastReader itemForecasts,
        IConnectionReader connectionReader)
        : ControllerBase
#pragma warning restore S107
    {
        private const string StartDateMustBeBeforeEndDateErrorMessage = "Start date must be before end date.";
        private const string HorizonMustBeOneOfErrorMessage = "Horizon must be one of 30, 60 or 90 days.";
        private const string StateMustNotBeEmptyErrorMessage = "State must not be empty.";
        private const string UnsupportedProcessBehaviorMetricTypeErrorMessage = "Unsupported process behavior metric type.";

        [HttpGet("throughput")]
        public ActionResult<RunChartDataDto<PortfolioRunChartWorkItemDto>> GetThroughput(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var throughput = portfolioMetricsService.GetThroughputForPortfolio(portfolio, startDate, endDate);
                return RunChartDataDto<PortfolioRunChartWorkItemDto>.From(
                    throughput, GetBlackoutDayIndicesArray(startDate, endDate), IsBlockedIn(portfolio), RowsOf(portfolioOnItsConnection));
            });
        }

        [HttpGet("started")]
        public ActionResult<RunChartDataDto<PortfolioRunChartWorkItemDto>> GetStartedItems(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var data = portfolioMetricsService.GetStartedItemsForPortfolio(portfolio, startDate, endDate);
                data.BlackoutDayIndices = GetBlackoutDayIndicesArray(startDate, endDate);
                return ToRunChartDataDto(data, portfolioOnItsConnection);
            });
        }

        [HttpGet("arrivals")]
        public ActionResult<RunChartDataDto<PortfolioRunChartWorkItemDto>> GetArrivals(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var data = portfolioMetricsService.GetArrivalsForPortfolio(portfolio, startDate, endDate);
                data.BlackoutDayIndices = GetBlackoutDayIndicesArray(startDate, endDate);
                return ToRunChartDataDto(data, portfolioOnItsConnection);
            });
        }

        [HttpGet("wipOverTime")]
        public ActionResult<RunChartDataDto<PortfolioRunChartWorkItemDto>> GetFeaturesInProgressOverTime(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var data = portfolioMetricsService.GetFeaturesInProgressOverTimeForPortfolio(portfolio, startDate, endDate);
                data.BlackoutDayIndices = GetBlackoutDayIndicesArray(startDate, endDate);

                // A Feature still open at the end of the range is aged to that day rather than to today,
                // the same anchor /wip and the aging chart use. Features that closed inside the range are
                // also in this chart, on the days they were open, and age does not apply to them.
                return ToRunChartDataDto(data, portfolioOnItsConnection, endDate);
            });
        }

        private RunChartDataDto<PortfolioRunChartWorkItemDto> ToRunChartDataDto(RunChartData data, PortfolioOnItsConnection portfolioOnItsConnection, DateTime? asOf = null)
            => RunChartDataDto<PortfolioRunChartWorkItemDto>.From(data, IsBlockedIn(portfolioOnItsConnection.Portfolio), RowsOf(portfolioOnItsConnection, asOf));

        // The run chart is typed to the base entity, but a blocked rule set belongs to a portfolio
        // and is evaluated against that portfolio's own Features.
        private Func<WorkItemBase, bool> IsBlockedIn(Portfolio portfolio)
            => item => item is Feature feature && blockedItemService.IsBlocked(feature, portfolio);

        private Func<WorkItemBase, bool, PortfolioRunChartWorkItemDto> RowsOf(PortfolioOnItsConnection portfolioOnItsConnection, DateTime? asOf = null)
            => (item, isBlocked) => new PortfolioRunChartWorkItemDto(item, clock, isBlocked, asOf) { Estimate = WorkItemEstimateDto.For(portfolioOnItsConnection, item) };

        [HttpGet("wip")]
        public async Task<ActionResult<IEnumerable<FeatureDto>>> GetInProgressFeatures(int portfolioId, [FromQuery] DateTime asOfDate)
        {
            return await this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, async (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var features = portfolioMetricsService.GetInProgressFeaturesForPortfolio(portfolio, asOfDate).ToList();
                var forecasts = await itemForecasts.ForecastsOf([.. features.Select(f => f.Id)], ForecastParts.CompletionAndStarts);
                var forecastWindowStart = clock.TodayAsUtcMidnight;
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                    forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

                // The population and the age are already as of the chosen day, but the state would otherwise
                // be today's — and the aging chart buckets by state, so features that have moved on to a Done
                // state since would fall out of the chart entirely.
                var statesAsOf = portfolioMetricsService.GetFeatureStatesAsOf(portfolio, features, asOfDate);

                // For a past range, "is it blocked" cannot be answered by evaluating the
                // blocked rule against today's feature — the state it matches on has moved on since. The
                // captured per-portfolio spells are the record of what was true back then, so a historic read
                // prefers them. A feature with no capture history at all predates capture, and there the live
                // rule is the only answer available; a feature WITH history but no covering spell reads not
                // blocked — absence of a spell is evidence, not a gap. This mirrors the team read.
                var asOfDay = DateOnly.FromDateTime(asOfDate);
                var isHistoricRange = asOfDay < clock.Today;
                var featureIds = features.Select(f => f.Id).ToList();

                // Indexed once rather than scanned per feature: both lookups sit inside the projection below,
                // so a linear Contains/FirstOrDefault makes a portfolio of n features cost O(n²).
                var openSpellByFeature = (isHistoricRange
                        ? featureBlockedTransitionRepository.GetBlockedTransitionsAt(portfolio.Id, asOfDay)
                        : [])
                    .GroupBy(transition => transition.FeatureId)
                    .ToDictionary(group => group.Key, group => group.First());
                var idsWithBlockedHistory = (isHistoricRange
                        ? featureBlockedTransitionRepository.GetFeatureIdsWithBlockedHistory(portfolio.Id, featureIds)
                        : [])
                    .ToHashSet();

                // The open per-portfolio blocked spell supplies the live blockedSince (its enter timestamp)
                // for each currently-blocked feature — null when the feature has no open spell.
                var openSpells = featureBlockedTransitionRepository.GetOpenSpellsForPortfolio(portfolio.Id);

                var stalenessPolicy = StalenessPolicy.For(portfolio);

                // Age is anchored on asOfDate, not today, so the portfolio aging chart and its percentile
                // card agree for the same range.
                var unitNames = unitReader.NamesOf(Feature.LeafUnitIdsOf(features));
                return features.Select(f =>
                {
                    var answerFromHistory = isHistoricRange && idsWithBlockedHistory.Contains(f.Id);
                    var blockedSpell = openSpellByFeature.GetValueOrDefault(f.Id);

                    var isBlocked = answerFromHistory ? blockedSpell != null : blockedItemService.IsBlocked(f, portfolio);
                    var liveBlockedSince = openSpells.TryGetValue(f.Id, out var openSpell) ? openSpell.EnteredAt : (DateTime?)null;
                    var blockedSince = answerFromHistory ? blockedSpell?.EnteredAt : liveBlockedSince;

                    var dto = new FeatureDto(f, forecasts[f.Id], clock, blackoutPeriods, isBlocked, blockedSince, unitNames, null, null, asOfDate, statesAsOf.GetValueOrDefault(f.Id)) { Estimate = WorkItemEstimateDto.For(portfolioOnItsConnection, f) };
                    dto.CarryStaleness(stalenessPolicy, clock.Zone, asOfDay);
                    return dto;
                });
            });
        }

        [HttpGet("cycleTimePercentiles")]
        public ActionResult<IEnumerable<PercentileValue>> GetCycleTimePercentiles(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int? definitionId = null)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("cycleTimePercentiles", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                IsNamedRequest(definitionId)
                    ? portfolioMetricsService.GetNamedCycleTimePercentilesForPortfolio(portfolio, startDate, endDate, definitionId!.Value)
                    : portfolioMetricsService.GetCycleTimePercentilesForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("workItemAgePercentiles")]
        public ActionResult<IEnumerable<PercentileValue>> GetWorkItemAgePercentiles(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("workItemAgePercentiles", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetWorkItemAgePercentilesForPortfolio(portfolio, endDate));
        }

        [HttpGet("ageInStatePercentiles")]
        public ActionResult<IEnumerable<AgeInStatePercentilesDto>> GetAgeInStatePercentiles(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("ageInStatePercentiles", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetAgeInStatePercentilesForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("cumulativeStateTime")]
        public ActionResult<CumulativeStateTimeDto> GetCumulativeStateTime(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int[]? itemIds = null, [FromQuery] int? definitionId = null)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("cumulativeStateTime", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetCumulativeStateTimeForPortfolio(portfolio, startDate, endDate, itemIds, definitionId));
        }

        [HttpGet("cumulativeStateTime/items")]
        public ActionResult<CumulativeStateTimeItemsDto> GetCumulativeStateTimeItems(int portfolioId, [FromQuery] string? state, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int[]? itemIds = null)
        {
            if (string.IsNullOrWhiteSpace(state))
            {
                return BadRequest(StateMustNotBeEmptyErrorMessage);
            }

            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("cumulativeStateTime/items", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetCumulativeStateTimeItemsForPortfolio(portfolio, state, startDate, endDate, itemIds));
        }

        [HttpGet("cumulativeStateTime/candidates")]
        public ActionResult<CumulativeStateTimeCandidatesDto> GetCumulativeStateTimeCandidates(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("cumulativeStateTime/candidates", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetCumulativeStateTimeCandidatesForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("cycleTimeData")]
        public async Task<ActionResult<IEnumerable<FeatureDto>>> GetCycleTimeData(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int? definitionId = null)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("cycleTimeData", portfolioId, startDate, endDate);
            return await this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, async (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var data = portfolioMetricsService.GetNamedCycleTimeDataForPortfolio(portfolio, startDate, endDate, IsNamedRequest(definitionId) ? definitionId : null);
                var features = data.Select(entry => entry.Feature).ToList();
                var forecasts = await itemForecasts.ForecastsOf([.. features.Select(f => f.Id)], ForecastParts.CompletionAndStarts);
                var forecastWindowStart = clock.TodayAsUtcMidnight;
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                    forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));
                var unitNames = unitReader.NamesOf(Feature.LeafUnitIdsOf(features));
                return data.Select(entry => new FeatureDto(entry.Feature, forecasts[entry.Feature.Id], clock, blackoutPeriods, blockedItemService.IsBlocked(entry.Feature, portfolio), null, unitNames, namedCycleTimes: entry.NamedCycleTimes) { Estimate = WorkItemEstimateDto.For(portfolioOnItsConnection, entry.Feature) });
            });
        }

        [HttpGet("allFeaturesForSizeChart")]
        public async Task<ActionResult<IEnumerable<FeatureDto>>> GetAllFeaturesForSizeChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return await this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, async (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var features = portfolioMetricsService.GetAllFeaturesForSizeChart(portfolio, startDate, endDate).ToList();
                var forecasts = await itemForecasts.ForecastsOf([.. features.Select(f => f.Id)], ForecastParts.CompletionAndStarts);
                var forecastWindowStart = clock.TodayAsUtcMidnight;
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                    forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));
                var unitNames = unitReader.NamesOf(Feature.LeafUnitIdsOf(features));
                return features.Select(f => new FeatureDto(f, forecasts[f.Id], clock, blackoutPeriods, blockedItemService.IsBlocked(f, portfolio), null, unitNames) { Estimate = WorkItemEstimateDto.For(portfolioOnItsConnection, f) });
            });
        }

        [HttpGet("sizePercentiles")]
        public ActionResult<IEnumerable<PercentileValue>> GetSizePercentiles(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetSizePercentilesForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("multiitemforecastpredictabilityscore")]
        public ActionResult<ForecastPredictabilityScore> GetMultiItemForecastPredictabilityScore(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, portfolio => portfolioMetricsService.GetMultiItemForecastPredictabilityScoreForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("totalWorkItemAge")]
        public ActionResult<int> GetTotalWorkItemAge(int portfolioId, [FromQuery] DateTime asOfDate)
        {
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) => portfolioMetricsService.GetTotalWorkItemAge(portfolio, asOfDate));
        }

        [HttpGet("throughputInfo")]
        public ActionResult<ThroughputInfoDto> GetThroughputInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetThroughputInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("arrivalsInfo")]
        public ActionResult<ArrivalsInfoDto> GetArrivalsInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetArrivalsInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("featureSizePercentilesInfo")]
        public ActionResult<FeatureSizePercentilesInfoDto> GetFeatureSizePercentilesInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetFeatureSizePercentilesInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("wipOverviewInfo")]
        public ActionResult<WipOverviewInfoDto> GetWipOverviewInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetWipOverviewInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("flowEfficiencyInfo")]
        public ActionResult<FlowEfficiencyInfoDto> GetFlowEfficiencyInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetFlowEfficiencyInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("totalWorkItemAgeInfo")]
        public ActionResult<TotalWorkItemAgeInfoDto> GetTotalWorkItemAgeInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetTotalWorkItemAgeInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("predictabilityScoreInfo")]
        public ActionResult<PredictabilityScoreInfoDto> GetPredictabilityScoreInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetPredictabilityScoreInfoForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("cycleTimePercentilesInfo")]
        public ActionResult<CycleTimePercentilesInfoDto> GetCycleTimePercentilesInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int? definitionId = null)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                portfolioMetricsService.GetCycleTimePercentilesInfoForPortfolio(portfolio, startDate, endDate, definitionId));
        }

        [HttpGet("withinSleInfo")]
        public ActionResult<WithinSleInfoDto> GetWithinSleInfo(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                withinSleInfoQuery.GetForPortfolio(portfolio, startDate, endDate));
        }

        [HttpGet("throughput/pbc")]
        public ActionResult<ProcessBehaviourChart> GetThroughputProcessBehaviourChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                AnnotateBlackoutDays(portfolioMetricsService.GetThroughputProcessBehaviourChart(portfolio, startDate, endDate), startDate, endDate));
        }

        [HttpGet("arrivals/pbc")]
        public ActionResult<ProcessBehaviourChart> GetArrivalsProcessBehaviourChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                AnnotateBlackoutDays(portfolioMetricsService.GetArrivalsProcessBehaviourChart(portfolio, startDate, endDate), startDate, endDate));
        }

        [HttpGet("wipOverTime/pbc")]
        public ActionResult<ProcessBehaviourChart> GetWipProcessBehaviourChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                AnnotateBlackoutDays(portfolioMetricsService.GetWipProcessBehaviourChart(portfolio, startDate, endDate), startDate, endDate));
        }

        [HttpGet("totalWorkItemAge/pbc")]
        public ActionResult<ProcessBehaviourChart> GetTotalWorkItemAgeProcessBehaviourChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                AnnotateBlackoutDays(portfolioMetricsService.GetTotalWorkItemAgeProcessBehaviourChart(portfolio, startDate, endDate), startDate, endDate));
        }

        [HttpGet("cycleTime/pbc")]
        public ActionResult<ProcessBehaviourChart> GetCycleTimeProcessBehaviourChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            LogDateBoundaries("cycleTime/pbc", portfolioId, startDate, endDate);
            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                AnnotateBlackoutDays(portfolioMetricsService.GetCycleTimeProcessBehaviourChart(portfolio, startDate, endDate), startDate, endDate));
        }

        [HttpGet("cycleTime/outliers")]
        public ActionResult<CycleTimeOutliersDto> GetCycleTimeOutliers(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] int? definitionId = null)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                CycleTimeOutliersDto.From(portfolioMetricsService.GetCycleTimeOutliers(portfolio, startDate, endDate, definitionId)));
        }

        [HttpGet("featureSize/pbc")]
        public ActionResult<ProcessBehaviourChart> GetFeatureSizeProcessBehaviourChart(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                AnnotateBlackoutDays(portfolioMetricsService.GetFeatureSizeProcessBehaviourChart(portfolio, startDate, endDate), startDate, endDate));
        }

        [HttpGet("estimationVsCycleTime")]
        public ActionResult<EstimationVsCycleTimeResponse> GetEstimationVsCycleTimeData(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolio) => portfolioMetricsService.GetEstimationVsCycleTimeData(portfolio, startDate, endDate));
        }

        [HttpGet("featureSizeEstimation")]
        public ActionResult<FeatureSizeEstimationResponse> GetFeatureSizeEstimationData(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolio) => portfolioMetricsService.GetFeatureSizeEstimationData(portfolio, startDate, endDate));
        }

        [HttpGet("blockedCountHistory")]
        public ActionResult<IEnumerable<BlockedCountSnapshotDto>> GetBlockedCountHistory(int portfolioId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
            {
                var start = DateOnly.FromDateTime(startDate.Date);
                var end = DateOnly.FromDateTime(endDate.Date);
                return BlockedCountSeriesBuilder
                    .BuildDailySeries(blockedCountSnapshotRepository, portfolioId, OwnerType.Portfolio, start, end)
                    .Select(s => new BlockedCountSnapshotDto
                    {
                        RecordedAt = s.RecordedAt.ToString("yyyy-MM-dd"),
                        BlockedCount = s.BlockedCount,
                    });
            });
        }

        /// <summary>
        /// Serves the persisted percentiles trend for one metric family. <paramref name="metricType"/> is
        /// additive and defaults to cycle time, so requests written against the original contract are
        /// unchanged on the wire. Work Item Age has no horizon dimension — a horizon sent alongside it is
        /// ignored in favour of the horizon-less series (see PercentilesOverTimeSeriesQuery).
        /// <paramref name="startDate"/> and <paramref name="endDate"/> are an optional window on the
        /// recorded day, inclusive at both ends; either may be omitted on its own and omitting both
        /// returns the full history, so the shipped request shape keeps its shipped meaning. They are
        /// nullable because a non-nullable [FromQuery] parameter is required by the model binder.
        /// </summary>
        [HttpGet("percentiles-over-time")]
        public ActionResult<IEnumerable<PercentilesOverTimeSnapshotDto>> GetPercentilesOverTime(int portfolioId, [FromQuery] int? horizon, [FromQuery] MetricType metricType = MetricType.CycleTime, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            if (IsInvertedWindow(startDate, endDate))
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                percentilesOverTimeSeriesQuery
                    .GetSeries(portfolioId, OwnerType.Portfolio, metricType, horizon, AsRecordedDay(startDate), AsRecordedDay(endDate))
                    .Select(snapshot => new PercentilesOverTimeSnapshotDto(snapshot)));
        }

        /// <summary>
        /// Serves the persisted process-behaviour (natural process limits) trend for one metric family.
        /// Read-only: the widget re-plots the days the recording pipeline judged honest, it never triggers
        /// a recompute. An unknown <paramref name="type"/> is rejected with 400 rather than answered with
        /// an empty 200 — an empty array is indistinguishable from "nothing recorded yet" and would make
        /// the widget lie about why it is empty. An inverted <paramref name="startDate"/>/
        /// <paramref name="endDate"/> window is rejected for the same reason: it would come back empty and
        /// the widget would report it as an honest "nothing in the selected range".
        /// </summary>
        [HttpGet("process-behavior-over-time")]
        public ActionResult<IEnumerable<ProcessBehaviorSnapshotDto>> GetProcessBehaviorOverTime(int portfolioId, [FromQuery] ProcessBehaviorMetricType type = ProcessBehaviorMetricType.Throughput, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            if (!Enum.IsDefined(type))
            {
                return BadRequest(UnsupportedProcessBehaviorMetricTypeErrorMessage);
            }

            if (IsInvertedWindow(startDate, endDate))
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (portfolio) =>
                processBehaviorSeriesQuery
                    .GetSeries(portfolioId, OwnerType.Portfolio, type, AsRecordedDay(startDate), AsRecordedDay(endDate))
                    .Select(snapshot => new ProcessBehaviorSnapshotDto(snapshot)));
        }

        /// <summary>
        /// Serves the stored Within SLE record of one trailing window, day by day, with the SLE set now. A horizon
        /// the record does not keep is refused rather than answered empty, which would read as nothing recorded.
        /// </summary>
        [HttpGet("within-sle-over-time")]
        public ActionResult<WithinSleOverTimeDto> GetWithinSleOverTime(int portfolioId, [FromQuery] int horizon = 30, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            if (!WithinSleSnapshotWriter.Horizons.Contains(horizon))
            {
                return BadRequest(HorizonMustBeOneOfErrorMessage);
            }

            if (IsInvertedWindow(startDate, endDate))
            {
                return BadRequest(StartDateMustBeBeforeEndDateErrorMessage);
            }

            return this.GetPortfolioByIdAnExecuteAction(unitReader, portfolioId, (_) =>
                withinSleOverTimeSeriesQuery.GetSeries(portfolioId, OwnerType.Portfolio, horizon, AsRecordedDay(startDate), AsRecordedDay(endDate)));
        }

        /// <summary>
        /// A window is only invertible when BOTH bounds are supplied — a lone bound has nothing to be
        /// inverted against and stays a legal open-ended request.
        /// </summary>
        private static bool IsInvertedWindow(DateTime? startDate, DateTime? endDate)
            => startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date;

        private static DateOnly? AsRecordedDay(DateTime? bound)
            => bound.HasValue ? DateOnly.FromDateTime(bound.Value.Date) : null;

        [HttpGet("blockedItemsAtDate")]
        public ActionResult<IEnumerable<WorkItemDto>> GetBlockedItemsAtDate(int portfolioId, [FromQuery] DateTime date)
        {
            return this.GetPortfolioOnItsConnectionAndExecuteAction(unitReader, connectionReader, portfolioId, (portfolioOnItsConnection) =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var targetDate = DateOnly.FromDateTime(date.Date);
                var today = clock.Today;

                if (targetDate >= today)
                {
                    return portfolioMetricsService
                        .GetBlockedEligibleFeaturesForPortfolio(portfolio)
                        .Where(f => blockedItemService.IsBlocked(f, portfolio))
                        .Select(f => new WorkItemDto(f, clock, isBlocked: true, [], f.CurrentStateEnteredAt) { Estimate = WorkItemEstimateDto.For(portfolioOnItsConnection, f) });
                }

                // Reconstruct past membership READ-ONLY from feature-keyspace spell intervals (never
                // persisted; upholds the blockedMembershipAtDate source_of_truth). GetBlockedTransitionsAt
                // encodes the half-open overlap EnteredAt < startOfNextDate && (LeftAt == null || LeftAt >= startOfDate).
                var blockedFeatureIds = featureBlockedTransitionRepository
                    .GetBlockedTransitionsAt(portfolio.Id, targetDate)
                    .Select(transition => transition.FeatureId)
                    .ToHashSet();

                // Read-side defensive intersection: a feature that has left the portfolio is
                // excluded even on dates inside its spell, mirroring the team drill-through shape.
                var reconstructed = portfolioMetricsService
                    .GetBlockedEligibleFeaturesForPortfolio(portfolio)
                    .Where(feature => blockedFeatureIds.Contains(feature.Id))
                    .Select(feature => new WorkItemDto(feature, clock, isBlocked: true, [], feature.CurrentStateEnteredAt) { Estimate = WorkItemEstimateDto.For(portfolioOnItsConnection, feature) })
                    .ToList();

                ReconcileReconstructedCountWithSnapshot(portfolioId, OwnerType.Portfolio, targetDate, reconstructed.Count);

                return reconstructed;
            });
        }

        // Reconciliation guard: where a captured BlockedCountSnapshot exists for the requested date,
        // compare it against the reconstructed membership count. A divergence signals a capture gap and must
        // never be silent — surface it as a structured warning.
        private void ReconcileReconstructedCountWithSnapshot(int ownerId, OwnerType ownerType, DateOnly targetDate, int reconstructedCount)
        {
            var snapshot = blockedCountSnapshotRepository.GetOnDate(ownerId, ownerType, targetDate);

            if (snapshot is null || snapshot.BlockedCount == reconstructedCount)
            {
                return;
            }

            // Stryker disable once all: diagnostic log text is not behaviour (the guard condition above is what matters)
            logger.LogWarning(
                "Blocked-membership reconstruction for {OwnerType} {OwnerId} at {Date:yyyy-MM-dd} diverged from the captured snapshot (reconstructed {ReconstructedCount}, snapshot {SnapshotCount}); a transition-capture gap is likely.",
                ownerType, ownerId, targetDate, reconstructedCount, snapshot.BlockedCount);
        }

        private int[] GetBlackoutDayIndicesArray(DateTime startDate, DateTime endDate)
        {
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(startDate, endDate);
            return blackoutPeriods.GetBlackoutDayIndices(startDate, endDate).OrderBy(i => i).ToArray();
        }

        private ProcessBehaviourChart AnnotateBlackoutDays(ProcessBehaviourChart chart, DateTime startDate, DateTime endDate)
        {
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(startDate, endDate);
            return blackoutPeriods.AnnotateBlackoutDays(chart);
        }

        private void LogDateBoundaries(string endpoint, int portfolioId, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Metrics request {Endpoint} for portfolio {PortfolioId}: startDate={StartDate:yyyy-MM-dd} endDate={EndDate:yyyy-MM-dd} (Kind={StartKind}/{EndKind})",
                endpoint, portfolioId, startDate, endDate, startDate.Kind, endDate.Kind);
        }

        private static bool IsNamedRequest(int? definitionId) => definitionId is > 0;
    }
}