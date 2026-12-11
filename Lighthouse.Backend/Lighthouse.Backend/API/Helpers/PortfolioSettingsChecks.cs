using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>
    /// The checks a Portfolio's settings pass before they are stored, in the edit's order; create and edit both run them.
    /// The baseline check stays in the controllers: an architecture rule lists the types that may call the metrics code it needs.
    /// </summary>
    public static class PortfolioSettingsChecks
    {
        public static ObjectResult? RefusalOf(
            ControllerBase controller,
            OwnerSettingRefusals ownerSettingRefusals,
            IBlockedItemService blockedItemService,
            PortfolioToCheck portfolioToCheck,
            PortfolioSettingDto portfolioSetting)
        {
            var stateMappingValidation = StateMappingValidator.ValidateSettings(portfolioSetting, portfolioToCheck.Stored?.Portfolio);
            if (!stateMappingValidation.IsValid)
            {
                return controller.BadRequest(stateMappingValidation.Errors);
            }

            if (StalenessThresholdValidator.Validate(portfolioSetting.StalenessThresholdDays, portfolioSetting.BlockedStalenessThresholdDays) is { } stalenessError)
            {
                return controller.BadRequest(stalenessError);
            }

            if (portfolioToCheck.Unit != null)
            {
                var blockedError = RuleSetValidation.ValidateBlockedRuleSet(
                    portfolioSetting.BlockedRuleSetJson, portfolioToCheck.Unit.Portfolio, portfolioToCheck.Unit.Connection, blockedItemService);
                if (blockedError != null)
                {
                    return controller.BadRequest(blockedError);
                }
            }

            return ownerSettingRefusals.RefusalOf(controller, SettingsOwnerKind.Portfolio, portfolioToCheck.Unit, portfolioToCheck.FoundConnection, portfolioSetting);
        }
    }
}
