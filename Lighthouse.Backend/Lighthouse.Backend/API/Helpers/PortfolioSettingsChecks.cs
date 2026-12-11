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
    /// An answer a connection policy gives is returned; a value that refuses itself throws, and the filter answers. Built values come back only with no refusal.
    /// </summary>
    public static class PortfolioSettingsChecks
    {
        public static ObjectResult? RefusalOf(
            ControllerBase controller,
            OwnerSettingRefusals ownerSettingRefusals,
            IBlockedItemService blockedItemService,
            PortfolioToCheck portfolioToCheck,
            PortfolioSettingDto portfolioSetting,
            out PortfolioSettingsBuilt? built)
        {
            built = null;
            var stateMappingValidation = StateMappingValidator.ValidateSettings(portfolioSetting, portfolioToCheck.Stored?.Portfolio);
            if (!stateMappingValidation.IsValid)
            {
                return controller.BadRequest(stateMappingValidation.Errors);
            }

            var staleness = StalenessThresholds.Taking(portfolioSetting.StalenessThresholdDays, portfolioSetting.BlockedStalenessThresholdDays);

            if (portfolioToCheck.Unit != null)
            {
                var blockedError = RuleSetValidation.ValidateBlockedRuleSet(
                    portfolioSetting.BlockedRuleSetJson, portfolioToCheck.Unit.Portfolio, portfolioToCheck.Unit.Connection, blockedItemService);
                if (blockedError != null)
                {
                    return controller.BadRequest(blockedError);
                }
            }

            var refusal = ownerSettingRefusals.RefusalOf(controller, SettingsOwnerKind.Portfolio, portfolioToCheck.Unit, portfolioToCheck.FoundConnection, portfolioSetting);
            if (refusal == null)
            {
                built = new PortfolioSettingsBuilt(staleness);
            }

            return refusal;
        }
    }
}
