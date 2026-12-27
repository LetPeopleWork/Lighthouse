using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Modules.Access.Application;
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
        IConnectionReader connections,
        UnitsOpenToReaderLookup unitsOpenToReader)
        : ControllerBase
    {
        [HttpGet("schema")]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        [ProducesResponseType<WorkItemRuleSchema>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult GetSchema(int portfolioId)
        {
            var unitOnItsConnection = units.UpperUnitOnItsConnection(connections, portfolioId);
            if (unitOnItsConnection == null)
            {
                return NotFound(DeliveryUnitWords.UnitNotFound(portfolioId));
            }

            var schema = deliveryRuleService.GetRuleSchema(unitOnItsConnection.Connection);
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
            var upperUnit = units.FindUpperUnit(portfolioId);
            if (upperUnit == null)
            {
                return NotFound(DeliveryUnitWords.UnitNotFound(portfolioId));
            }

            var ruleSet = ConvertToRuleSet(request);
            var result = deliveryRuleService.GetMatchingFeaturesForRuleset(ruleSet, featureListReader.FeaturesOfUpperUnit(upperUnit.Id)).ToList();
            var forecasts = await itemForecasts.ForecastsOf([.. result.Select(feature => feature.Id).Distinct()], ForecastParts.Completion);
            var forecastWindowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

            var openToReader = await unitsOpenToReader.AmongTheUnitsOf(User, result, HttpContext?.RequestAborted ?? default);
            var matchingFeatures = new List<FeatureDto>(result.Select(f => new FeatureDto(f, forecasts[f.Id], clock, blackoutPeriods, f.UpperUnits.Any(p => blockedItemService.IsBlocked(f, p)), null, openToReader)));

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
                Mode = DeliveryRuleSet.ModeFor(request.Mode),
                Conditions = request.Rules.Select(r => new WorkItemRuleCondition
                {
                    FieldKey = r.FieldKey,
                    Operator = r.Operator,
                    Value = r.Value
                }).ToList()
            };
        }
    }
}
