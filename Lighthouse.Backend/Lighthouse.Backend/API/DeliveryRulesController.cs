using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/portfolios/{portfolioId:int}/delivery-rules")]
    [Route("api/latest/portfolios/{portfolioId:int}/delivery-rules")]
    [ApiController]
    public class DeliveryRulesController(
        IUnitReader units,
        IDeliveryRuleService deliveryRuleService,
        IBlackoutPeriodService blackoutPeriodService,
        IBlockedItemService blockedItemService,
        ILighthouseClock clock,
        IItemForecastReader itemForecasts,
        IFeatureListReader featureListReader,
        IConnectionReader connections)
        : ControllerBase
    {
        [HttpGet("schema")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        [ProducesResponseType<WorkItemRuleSchema>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult GetSchema(int portfolioId)
        {
            var portfolio = units.PortfolioOnItsConnection(connections, portfolioId);
            if (portfolio == null)
            {
                return NotFound($"Portfolio with ID {portfolioId} not found");
            }

            var schema = deliveryRuleService.GetRuleSchema(portfolio.Connection);
            return Ok(schema);
        }

        [HttpPost("validate")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        [ProducesResponseType<List<FeatureDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<List<FeatureDto>>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Validate(int portfolioId, [FromBody] ValidateDeliveryRulesRequest request)
        {
            var portfolio = units.FindPortfolio(portfolioId);
            if (portfolio == null)
            {
                return NotFound($"Portfolio with ID {portfolioId} not found");
            }

            var ruleSet = ConvertToRuleSet(request);
            var result = deliveryRuleService.GetMatchingFeaturesForRuleset(ruleSet, featureListReader.FeaturesOfPortfolio(portfolio.Id)).ToList();
            var forecasts = await itemForecasts.ForecastsOf([.. result.Select(feature => feature.Id).Distinct()], ForecastParts.Completion);
            var forecastWindowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

            var unitNames = units.NamesOf(Feature.LeafUnitIdsOf(result));
            var matchingFeatures = new List<FeatureDto>(result.Select(f => new FeatureDto(f, forecasts[f.Id], clock, blackoutPeriods, f.Portfolios.Any(p => blockedItemService.IsBlocked(f, p)), null, unitNames)));

            if (matchingFeatures.Count == 0)
            {
                return BadRequest(matchingFeatures);
            }

            return Ok(matchingFeatures);
        }

        private static WorkItemRuleSet ConvertToRuleSet(ValidateDeliveryRulesRequest request)
        {
            return new WorkItemRuleSet
            {
                Mode = NormaliseMode(request.Mode),
                Conditions = request.Rules.Select(r => new WorkItemRuleCondition
                {
                    FieldKey = r.FieldKey,
                    Operator = r.Operator,
                    Value = r.Value
                }).ToList()
            };
        }

        private static string NormaliseMode(string? mode)
        {
            return string.Equals(mode, WorkItemRuleSet.ModeOr, StringComparison.OrdinalIgnoreCase)
                ? WorkItemRuleSet.ModeOr
                : WorkItemRuleSet.ModeAnd;
        }
    }
}
