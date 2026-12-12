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
        IFeatureListReader featureListReader,
        IRefinementSettingsStore refinementSettings)
        : ControllerBase
    {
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

                var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id), HttpContext?.RequestAborted ?? default);
                var teamDto = team.CreateTeamDto(allPortfolios, featureListReader.FeaturesOfPortfolios([.. allPortfolios.Select(p => p.Id)]), capacity, clock.Today, refinementSettings.HasRefinementStates(team.Id), readablePortfolioIdSet);
                var throughputSettings = capacity.ThroughputWindowOn(clock.Today);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasThroughputBlackoutOverlap = blackoutPeriods.HasOverlapWithDateRange(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasForecastFilter = forecastFilterRuleService.GetEffectiveRuleSet(capacity.ForecastFilterRuleSetJson) != null;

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
            var baselineValidation = BaselineValidationService.Validate(
                teamSetting.ProcessBehaviourChartBaselineStartDate,
                teamSetting.ProcessBehaviourChartBaselineEndDate,
                teamSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            var storedTeam = unitReader.TeamOnItsConnection(connectionReader, teamId);
            var stored = storedTeam is null ? null : new StoredTeam(storedTeam, (await leafCapacityStore.ForTeam(UnitId.ForTeam(teamId), HttpContext?.RequestAborted ?? default)).ThroughputHistoryDays);
            if (TeamSettingsChecks.RefusalOf(this, ownerSettingRefusals, forecastFilterRuleService, blockedItemService,
                    new TeamToCheck(stored, storedTeam, storedTeam?.Connection, canUsePremiumFeatures, refinementSettings.Of(teamId)), teamSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            if (storedTeam is null)
            {
                return NotFound();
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
                ApplyRequestedSettings(OnTheConnectionItIsStoredOn(team, storedTeam.Connection), teamSetting, built!, canUsePremiumFeatures);
                savedTeam = team;
            }, cancellationToken);

            var saved = outcome is UnitSaveOutcome.UnitSaved && savedTeam is not null
                ? await leafCapacityStore.ForTeam(UnitId.ForTeam(savedTeam.Id), HttpContext?.RequestAborted ?? default)
                : null;
            return AnswerTo(outcome, savedTeam, storedTeam.Connection, saved);
        }

        private void ApplyRequestedSettings(TeamOnItsConnection teamOnItsConnection, TeamSettingDto teamSetting, TeamSettingsBuilt built, bool canUsePremiumFeatures)
        {
            var team = teamOnItsConnection.Team;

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

            teamOnItsConnection.SyncTeamWithTeamSettings(teamSetting, built);
            if (teamOnItsConnection.RefinementSettingsAsSaved(teamSetting, refinementSettings.Of(team.Id)) is { } refinement)
            {
                refinementSettings.Stage(team, refinement);
            }

            team.BlockedRuleSetJson = teamSetting.BlockedRuleSetJson;

            if (teamSetting.ConcurrencyToken.HasValue)
            {
                unitStore.ApplyConcurrencyTokenForEdit(team, teamSetting.ConcurrencyToken.Value);
            }
        }

        private ActionResult<TeamSettingDto> AnswerTo(UnitSaveOutcome outcome, Team? savedTeam, WorkTrackingSystemConnection storedOn, LeafCapacityView? capacity) => outcome switch
        {
            UnitSaveOutcome.ItemTypeNotMapped refused => this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused),
            UnitSaveOutcome.UnitSaved when savedTeam is not null && capacity is not null => Ok(new TeamSettingDto(OnTheConnectionItIsStoredOn(savedTeam, storedOn), capacity, clock.Today, refinementSettings.Of(savedTeam.Id))),
            UnitSaveOutcome.ChangedMeanwhile => this.SavedByAnotherMeanwhile(),
            _ => NotFound(),
        };

        // A save may move the Team to another connection, which is then the one its settings are answered from.
        private TeamOnItsConnection OnTheConnectionItIsStoredOn(Team team, WorkTrackingSystemConnection storedOn)
            => new(team, storedOn.Id == team.WorkTrackingSystemConnectionId
                ? storedOn
                : connectionReader.Find(team.WorkTrackingSystemConnectionId)!);

        [HttpGet("settings")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public async Task<ActionResult<TeamSettingDto>> GetTeamSettings(int teamId)
        {
            var cancellationToken = HttpContext?.RequestAborted ?? default;
            var view = await unitSettings.ReadTeamSettings(teamId, cancellationToken);

            if (view is not TeamSettingsView.Found found || connectionReader.Find(found.Team.WorkTrackingSystemConnectionId) is not { } connection)
            {
                return NotFound();
            }

            var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(found.Team.Id), cancellationToken);
            return Ok(SettingsOf(new TeamOnItsConnection(found.Team, connection), capacity));
        }

        private TeamSettingDto SettingsOf(TeamOnItsConnection teamOnItsConnection, LeafCapacityView capacity)
        {
            var team = teamOnItsConnection.Team;
            var connection = teamOnItsConnection.Connection;
            var teamSettingDto = teamOnItsConnection.ToTeamSettingDto(capacity, clock.Today, refinementSettings.Of(team.Id));
            teamSettingDto.BlockedRuleSetJson = blockedItemService.GetEffectiveRuleSetJson(team, connection);
            teamSettingDto.ForecastFilterRuleSetJson = forecastFilterRuleService.GetStoredRuleSetJsonForEditing(capacity.ForecastFilterRuleSetJson, connection);

            // A stage rule naming a field that went away would come back on the next save and fail its
            // validation, rejecting every later settings save; reading it without that field clears it.
            if (teamSettingDto.Refinement is { } refinement
                && StageRuleHealing.HealedStageRulesOf(refinementSettings.Of(team.Id)?.StageRules, connection, forecastFilterRuleService) is { } stageRules)
            {
                refinement.StageRules = new StageRulesDto(stageRules);
            }

            return teamSettingDto;
        }

        [HttpGet("forecast-filter/schema")]
        [RbacGuard(RbacGuardRequirement.TeamRead, ScopeIdRouteKey = "teamId")]
        public ActionResult<WorkItemRuleSchema> GetForecastFilterSchema(int teamId)
        {
            return this.GetTeamOnItsConnectionAndExecuteAction(unitReader, connectionReader, teamId, team => forecastFilterRuleService.GetSchema(team.Connection));
        }
    }
#pragma warning restore S6960
}
