using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>
    /// The checks a Team's settings pass before they are stored, in the order the edit has always run them.
    /// Creating and editing a Team both call it, so neither accepts what the other refuses. The baseline
    /// check, first in that order, stays with the two controllers: the Flow metrics Domain may be reached
    /// from outside only by the types its architecture list names.
    /// </summary>
    public static class TeamSettingsChecks
    {
        public static ObjectResult? RefusalOf(
            ControllerBase controller,
            OwnerSettingRefusals ownerSettingRefusals,
            IForecastFilterRuleService forecastFilterRuleService,
            IBlockedItemService blockedItemService,
            TeamToCheck teamToCheck,
            TeamSettingDto teamSetting)
        {
            var stored = teamToCheck.Stored?.Team;

            var stateMappingValidation = StateMappingValidator.ValidateSettings(teamSetting, stored);
            if (!stateMappingValidation.IsValid)
            {
                return controller.BadRequest(stateMappingValidation.Errors);
            }

            var refinementErrors = RefinementSettingsValidator.ValidateSettings(teamSetting, stored?.RefinementSettings);
            if (refinementErrors.Count > 0)
            {
                return controller.BadRequest(refinementErrors);
            }

            // An edit of a Team that is not stored has no Team to check; the caller answers not found.
            var throughputHistoryValid = teamToCheck.Unit == null
                || (stored == null
                    ? ThroughputHistoryValidator.IsValid(teamSetting)
                    : ThroughputHistoryValidator.IsValid(teamSetting, stored.ThroughputHistory));
            if (!throughputHistoryValid)
            {
                return controller.BadRequest(ThroughputHistoryValidator.ErrorMessage);
            }

            if (StalenessThresholdValidator.Validate(teamSetting.StalenessThresholdDays, teamSetting.BlockedStalenessThresholdDays) is { } stalenessError)
            {
                return controller.BadRequest(stalenessError);
            }

            if (ownerSettingRefusals.RefusalOf(controller, SettingsOwnerKind.Team, teamToCheck.Unit, teamToCheck.FoundConnection, teamSetting) is { } settingRefusal)
            {
                return settingRefusal;
            }

            if (RuleSetError(teamToCheck.Unit, teamSetting, forecastFilterRuleService, blockedItemService) is { } ruleSetError)
            {
                return controller.BadRequest(ruleSetError);
            }

            if (teamToCheck.CanUsePremiumFeatures)
            {
                var cycleTimeValidation = CycleTimeDefinitionValidator.ValidateSettings(teamSetting, stored?.CycleTimeDefinitions);
                if (!cycleTimeValidation.IsValid)
                {
                    return controller.BadRequest(cycleTimeValidation.Errors);
                }
            }

            return null;
        }

        private static string? RuleSetError(
            TeamOnItsConnection? team,
            TeamSettingDto teamSetting,
            IForecastFilterRuleService forecastFilterRuleService,
            IBlockedItemService blockedItemService)
        {
            if (team == null)
            {
                return null;
            }

            return RuleSetValidation.ValidateForecastFilterRuleSet(teamSetting.ForecastFilterRuleSetJson, team.Connection, forecastFilterRuleService)
                ?? RuleSetValidation.ValidateBlockedRuleSet(teamSetting.BlockedRuleSetJson, team.Team, team.Connection, blockedItemService)
                ?? RuleSetValidation.ValidateStageRules(teamSetting.Refinement?.StageRules, team.Connection, forecastFilterRuleService);
        }
    }
}
