using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    // S6960 counts the injected services and reads the one only the delete uses as a second job. It is one job:
    // this controller answers for one Team on its own route, and its delete hands the work to the unit
    // lifecycle. Splitting it off would give the same route a second controller and the delete guard a second place to drift.
#pragma warning disable S6960
    [Route("api/v1/teams/{teamId:int}")]
    [Route("api/latest/teams/{teamId:int}")]
    [ApiController]
    public class TeamController(
        IUnitReader unitReader,
        IConnectionReader connectionReader,
        IUnitStore unitStore,
        IPortfolioRepository portfolioRepository,
        IWorkItemRepository workItemRepository,
        IUnitSettings unitSettings,
        IBlackoutPeriodService blackoutPeriodService,
        IUnitLifecycle unitLifecycle,
        IRbacAdministrationService rbacAdministrationService,
        IForecastFilterRuleService forecastFilterRuleService,
        IBlockedItemService blockedItemService,
        ILicenseService licenseService,
        ILighthouseClock clock,
        OwnerSettingRefusals ownerSettingRefusals,
        ILeafCapacityStore leafCapacityStore,
        IFeatureListReader featureListReader)
        : ControllerBase
    {
        internal const int MinStalenessThresholdDays = 0;
        internal const int MaxStalenessThresholdDays = 365;

        internal static bool IsStalenessThresholdInRange(int stalenessThresholdDays)
        {
            return stalenessThresholdDays is >= MinStalenessThresholdDays and <= MaxStalenessThresholdDays;
        }

        [HttpGet]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamDto>> GetTeam(int teamId)
        {
            return await this.GetTeamByIdAnExecuteAction(unitReader, teamId, async team =>
            {
                var allPortfolios = portfolioRepository.AllWithoutForecasts().ToList();
                var portfolioIds = allPortfolios.Select(p => p.Id).ToArray();
                var readablePortfolioIds = await rbacAdministrationService
                    .GetReadablePortfolioIdsAsync(User, portfolioIds, HttpContext?.RequestAborted ?? default)
                    .ConfigureAwait(false);
                var readablePortfolioIdSet = (readablePortfolioIds ?? portfolioIds)
                    .ToHashSet();

                var teamDto = team.CreateTeamDto(allPortfolios, featureListReader.FeaturesOfPortfolios([.. allPortfolios.Select(p => p.Id)]), clock.Today, readablePortfolioIdSet);
                var throughputSettings = team.GetThroughputSettings(clock.Today);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasThroughputBlackoutOverlap = blackoutPeriods.HasOverlapWithDateRange(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasForecastFilter = forecastFilterRuleService.GetEffectiveRuleSet(team) != null;

                return teamDto;
            });
        }

        [HttpPost]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult> UpdateTeamData(int teamId, CancellationToken cancellationToken)
        {
            var refresh = await unitSettings.RequestRefresh(UnitId.ForTeam(teamId), cancellationToken);

            if (refresh is RefreshRequest.UnitToRefreshNotFound)
            {
                return NotFound(null);
            }

            if (refresh is RefreshRequest.UnitNeedsItemTypes)
            {
                return this.NeedsItemTypes();
            }

            return Ok();
        }

        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.CanDeleteUnit)]
        public async Task<IActionResult> DeleteTeam(int teamId, CancellationToken cancellationToken)
        {
            await unitLifecycle.Delete(UnitId.ForTeam(teamId), cancellationToken);

            return NoContent();
        }

        [HttpPut]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.TeamWrite, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamSettingDto>> UpdateTeam(int teamId, TeamSettingDto teamSetting)
        {
            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            if (RefusalOf(teamId, teamSetting, canUsePremiumFeatures) is { } refusal)
            {
                return refusal;
            }

            var cancellationToken = HttpContext?.RequestAborted ?? default;

            // Staged first so the Team's save commits the capacity together with the columns the previous release reads.
            if (await leafCapacityStore.Stage(UnitId.ForTeam(teamId), teamSetting.RequestedCapacity(), cancellationToken) is CapacityStaging.FeatureWipRefused refused)
            {
                return ownerSettingRefusals.FeatureWipRefused(this, refused);
            }

            Team? savedTeam = null;
            var outcome = await unitSettings.SaveTeam(teamId, team =>
            {
                ApplyRequestedSettings(team, teamSetting, canUsePremiumFeatures);
                savedTeam = team;
            }, cancellationToken);

            return AnswerTo(outcome, savedTeam);
        }

        private void ApplyRequestedSettings(Team team, TeamSettingDto teamSetting, bool canUsePremiumFeatures)
        {
            if (!canUsePremiumFeatures)
            {
                teamSetting.CycleTimeDefinitions = team.CycleTimeDefinitions
                    .Select(definition => new CycleTimeDefinitionDto(definition, true))
                    .ToList();
            }

            if (team.WorkItemRelatedSettingsChanged(teamSetting))
            {
                workItemRepository.RemoveWorkItemsForTeam(team.Id);
            }

            OnTheConnectionItIsStoredOn(team).SyncTeamWithTeamSettings(teamSetting);
            team.BlockedRuleSetJson = teamSetting.BlockedRuleSetJson;

            if (teamSetting.ConcurrencyToken.HasValue)
            {
                unitStore.ApplyConcurrencyTokenForEdit(team, teamSetting.ConcurrencyToken.Value);
            }
        }

        private ActionResult<TeamSettingDto> AnswerTo(UnitSaveOutcome outcome, Team? savedTeam) => outcome switch
        {
            UnitSaveOutcome.ItemTypeNotMapped refused => this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused),
            UnitSaveOutcome.UnitSaved when savedTeam is not null => Ok(new TeamSettingDto(OnTheConnectionItIsStoredOn(savedTeam), clock.Today)),
            UnitSaveOutcome.ChangedMeanwhile => this.SavedByAnotherMeanwhile(),
            _ => NotFound(),
        };

        // A save may move the Team to another connection, which is then the one its settings are answered from.
        private TeamOnItsConnection OnTheConnectionItIsStoredOn(Team team)
            => new(team, team.WorkTrackingSystemConnection is { } loaded && loaded.Id == team.WorkTrackingSystemConnectionId
                ? loaded
                : connectionReader.Find(team.WorkTrackingSystemConnectionId)!);

        [HttpGet("settings")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamSettingDto>> GetTeamSettings(int teamId)
        {
            var cancellationToken = HttpContext?.RequestAborted ?? default;
            var view = await unitSettings.ReadTeamSettings(teamId, cancellationToken);

            if (view is not TeamSettingsView.Found found)
            {
                return NotFound();
            }

            var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(found.Team.Id), cancellationToken);
            return Ok(SettingsOf(found.Team, capacity));
        }

        private TeamSettingDto SettingsOf(Team team, LeafCapacityView capacity)
        {
            var teamSettingDto = OnTheConnectionItIsStoredOn(team).ToTeamSettingDto(capacity, clock.Today);
            teamSettingDto.BlockedRuleSetJson = blockedItemService.GetEffectiveRuleSetJson(team, team.WorkTrackingSystemConnection);
            teamSettingDto.ForecastFilterRuleSetJson = forecastFilterRuleService.GetStoredRuleSetJsonForEditing(team, team.WorkTrackingSystemConnection);

            // A stage rule naming a field that went away would come back on the next save and fail its
            // validation, rejecting every later settings save; reading it without that field clears it.
            if (teamSettingDto.Refinement is { } refinement
                && StageRuleHealing.HealedStageRulesOf(team, team.WorkTrackingSystemConnection, forecastFilterRuleService) is { } stageRules)
            {
                refinement.StageRules = new StageRulesDto(stageRules);
            }

            return teamSettingDto;
        }

        [HttpGet("forecast-filter/schema")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public ActionResult<WorkItemRuleSchema> GetForecastFilterSchema(int teamId)
        {
            return this.GetTeamByIdAnExecuteAction(unitReader, teamId, team => forecastFilterRuleService.GetSchema(team.WorkTrackingSystemConnection));
        }

        private ObjectResult? RefusalOf(int teamId, TeamSettingDto teamSetting, bool canUsePremiumFeatures)
        {
            var baselineValidation = BaselineValidationService.Validate(
                teamSetting.ProcessBehaviourChartBaselineStartDate,
                teamSetting.ProcessBehaviourChartBaselineEndDate,
                teamSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var storedTeam = unitReader.FindTeam(teamId);

            var stateMappingValidation = StateMappingValidator.ValidateSettings(teamSetting, storedTeam);
            if (!stateMappingValidation.IsValid)
            {
                return BadRequest(stateMappingValidation.Errors);
            }

            var refinementErrors = RefinementSettingsValidator.ValidateSettings(teamSetting, storedTeam?.RefinementSettings);
            if (refinementErrors.Count > 0)
            {
                return BadRequest(refinementErrors);
            }

            if (!IsThroughputHistoryValid(storedTeam, teamSetting))
            {
                return BadRequest(ThroughputHistoryValidator.ErrorMessage);
            }

            var stalenessError = ValidateStalenessThresholds(teamSetting);
            if (stalenessError != null)
            {
                return BadRequest(stalenessError);
            }

            var storedTeamOnItsConnection = storedTeam is null ? null : OnTheConnectionItIsStoredOn(storedTeam);
            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Team, storedTeamOnItsConnection, storedTeamOnItsConnection?.Connection, teamSetting) is { } settingRefusal)
            {
                return settingRefusal;
            }

            var ruleSetError = ValidateTeamRuleSets(storedTeam, teamSetting);
            if (ruleSetError != null)
            {
                return BadRequest(ruleSetError);
            }

            if (canUsePremiumFeatures)
            {
                var cycleTimeValidation = CycleTimeDefinitionValidator.ValidateSettings(teamSetting, storedTeam?.CycleTimeDefinitions);
                if (!cycleTimeValidation.IsValid)
                {
                    return BadRequest(cycleTimeValidation.Errors);
                }
            }

            return null;
        }

        private static string? ValidateStalenessThresholds(TeamSettingDto teamSetting)
        {
            if (!IsStalenessThresholdInRange(teamSetting.StalenessThresholdDays))
            {
                return $"Staleness threshold must be between {MinStalenessThresholdDays} and {MaxStalenessThresholdDays} days.";
            }

            if (!IsStalenessThresholdInRange(teamSetting.BlockedStalenessThresholdDays))
            {
                return $"Blocked staleness threshold must be between {MinStalenessThresholdDays} and {MaxStalenessThresholdDays} days.";
            }

            return null;
        }

        private static bool IsThroughputHistoryValid(Team? storedTeam, TeamSettingDto teamSetting)
        {
            return storedTeam == null || ThroughputHistoryValidator.IsValid(teamSetting, storedTeam.ThroughputHistory);
        }

        private string? ValidateTeamRuleSets(Team? team, TeamSettingDto teamSetting)
        {
            if (team == null)
            {
                return null;
            }

            var filterError = RuleSetValidation.ValidateForecastFilterRuleSet(
                teamSetting.ForecastFilterRuleSetJson, team.WorkTrackingSystemConnection, forecastFilterRuleService);

            return filterError
                ?? RuleSetValidation.ValidateBlockedRuleSet(teamSetting.BlockedRuleSetJson, team, team.WorkTrackingSystemConnection, blockedItemService)
                ?? RuleSetValidation.ValidateStageRules(teamSetting.Refinement?.StageRules, team.WorkTrackingSystemConnection, forecastFilterRuleService);
        }
    }
#pragma warning restore S6960
}
