using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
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
    public class LeafUnitEndpoints(
        IUnitReader unitReader,
        IConnectionReader connectionReader,
        IUnitStore unitStore,
        IPortfolioRepository upperUnitRepository,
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
        [NonAction]
        public async Task<ActionResult<TeamDto>> Get(int unitId)
        {
            return await this.GetTeamByIdAnExecuteAction(unitReader, unitId, async leafUnit =>
            {
                var allUpperUnits = upperUnitRepository.AllWithoutForecasts().ToList();
                var upperUnitIds = allUpperUnits.Select(p => p.Id).ToArray();
                var readableUpperUnitIds = await rbacAdministrationService
                    .GetReadableUpperUnitIdsAsync(User, upperUnitIds, HttpContext?.RequestAborted ?? default)
                    .ConfigureAwait(false);
                var readableUpperUnitIdSet = (readableUpperUnitIds ?? upperUnitIds)
                    .ToHashSet();

                var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(leafUnit.Id), HttpContext?.RequestAborted ?? default);
                var leafUnitDto = leafUnit.CreateTeamDto(allUpperUnits, featureListReader.FeaturesOfUpperUnits([.. allUpperUnits.Select(p => p.Id)]), capacity, clock.Today, refinementSettings.HasRefinementStates(leafUnit.Id), readableUpperUnitIdSet);
                var throughputSettings = capacity.ThroughputWindowOn(clock.Today);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate);
                leafUnitDto.HasThroughputBlackoutOverlap = blackoutPeriods.HasOverlapWithDateRange(throughputSettings.StartDate, throughputSettings.EndDate);
                leafUnitDto.HasForecastFilter = forecastFilterRuleService.GetEffectiveRuleSet(capacity.ForecastFilterRuleSetJson) != null;

                return leafUnitDto;
            });
        }

        [NonAction]
        public async Task<ActionResult> Refresh(int unitId, CancellationToken cancellationToken)
        {
            var refresh = await unitSettings.RequestRefresh(UnitId.ForTeam(unitId), cancellationToken);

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

        [NonAction]
        public async Task<IActionResult> Delete(int unitId, CancellationToken cancellationToken)
        {
            await unitLifecycle.Delete(UnitId.ForTeam(unitId), cancellationToken);

            return NoContent();
        }

        [NonAction]
        public async Task<ActionResult<TeamSettingDto>> Save(int unitId, TeamSettingDto leafUnitSetting)
        {
            var baselineValidation = BaselineValidationService.Validate(
                leafUnitSetting.ProcessBehaviourChartBaselineStartDate,
                leafUnitSetting.ProcessBehaviourChartBaselineEndDate,
                leafUnitSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            var storedLeafUnit = unitReader.TeamOnItsConnection(connectionReader, unitId);
            var stored = storedLeafUnit is null ? null : new StoredTeam(storedLeafUnit, (await leafCapacityStore.ForTeam(UnitId.ForTeam(unitId), HttpContext?.RequestAborted ?? default)).ThroughputHistoryDays);
            if (TeamSettingsChecks.RefusalOf(this, ownerSettingRefusals, forecastFilterRuleService, blockedItemService,
                    new TeamToCheck(stored, storedLeafUnit, storedLeafUnit?.Connection, canUsePremiumFeatures, refinementSettings.Of(unitId)), leafUnitSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            if (storedLeafUnit is null)
            {
                return NotFound();
            }

            var cancellationToken = HttpContext?.RequestAborted ?? default;

            // Staged first so the Team's save commits the capacity together with the columns the previous release reads.
            if (await leafCapacityStore.Stage(UnitId.ForTeam(unitId), leafUnitSetting.RequestedCapacity(), cancellationToken) is CapacityStaging.FeatureWipRefused refused)
            {
                return ownerSettingRefusals.FeatureWipRefused(this, refused);
            }

            Team? savedLeafUnit = null;
            var outcome = await unitSettings.SaveTeam(unitId, leafUnit =>
            {
                ApplyRequestedSettings(OnTheConnectionItIsStoredOn(leafUnit, storedLeafUnit.Connection), leafUnitSetting, built!, canUsePremiumFeatures);
                savedLeafUnit = leafUnit;
            }, cancellationToken);

            var saved = outcome is UnitSaveOutcome.UnitSaved && savedLeafUnit is not null
                ? await leafCapacityStore.ForTeam(UnitId.ForTeam(savedLeafUnit.Id), HttpContext?.RequestAborted ?? default)
                : null;
            return AnswerTo(outcome, savedLeafUnit, storedLeafUnit.Connection, saved);
        }

        private void ApplyRequestedSettings(TeamOnItsConnection leafUnitOnItsConnection, TeamSettingDto leafUnitSetting, TeamSettingsBuilt built, bool canUsePremiumFeatures)
        {
            var leafUnit = leafUnitOnItsConnection.Team;

            if (!canUsePremiumFeatures)
            {
                leafUnitSetting.CycleTimeDefinitions = leafUnit.CycleTimeDefinitions
                    .Select(definition => new CycleTimeDefinitionDto(definition, true))
                    .ToList();
            }

            if (leafUnit.WorkItemRelatedSettingsChanged(leafUnitSetting))
            {
                workItemRepository.RemoveWorkItemsForTeam(leafUnit.Id);
            }

            leafUnitOnItsConnection.SyncTeamWithTeamSettings(leafUnitSetting, built);
            if (leafUnitOnItsConnection.RefinementSettingsAsSaved(leafUnitSetting, refinementSettings.Of(leafUnit.Id)) is { } refinement)
            {
                refinementSettings.Stage(leafUnit, refinement);
            }

            leafUnit.BlockedRuleSetJson = leafUnitSetting.BlockedRuleSetJson;

            if (leafUnitSetting.ConcurrencyToken.HasValue)
            {
                unitStore.ApplyConcurrencyTokenForEdit(leafUnit, leafUnitSetting.ConcurrencyToken.Value);
            }
        }

        private ActionResult<TeamSettingDto> AnswerTo(UnitSaveOutcome outcome, Team? savedLeafUnit, WorkTrackingSystemConnection storedOn, LeafCapacityView? capacity) => outcome switch
        {
            UnitSaveOutcome.ItemTypeNotMapped refused => this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused),
            UnitSaveOutcome.LevelNotFilledByConnection refused => this.LevelNotFilledByConnection(refused),
            UnitSaveOutcome.UnitSaved when savedLeafUnit is not null && capacity is not null => Ok(new TeamSettingDto(OnTheConnectionItIsStoredOn(savedLeafUnit, storedOn), capacity, clock.Today, refinementSettings.Of(savedLeafUnit.Id))),
            UnitSaveOutcome.ChangedMeanwhile => this.SavedByAnotherMeanwhile(),
            _ => NotFound(),
        };

        // A save may move the Team to another connection, which is then the one its settings are answered from.
        private TeamOnItsConnection OnTheConnectionItIsStoredOn(Team leafUnit, WorkTrackingSystemConnection storedOn)
            => new(leafUnit, storedOn.Id == leafUnit.WorkTrackingSystemConnectionId
                ? storedOn
                : connectionReader.Find(leafUnit.WorkTrackingSystemConnectionId)!);

        [NonAction]
        public async Task<ActionResult<TeamSettingDto>> Settings(int unitId)
        {
            var cancellationToken = HttpContext?.RequestAborted ?? default;
            var view = await unitSettings.ReadTeamSettings(unitId, cancellationToken);

            if (view is not TeamSettingsView.Found found || connectionReader.Find(found.Team.WorkTrackingSystemConnectionId) is not { } connection)
            {
                return NotFound();
            }

            var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(found.Team.Id), cancellationToken);
            return Ok(SettingsOf(new TeamOnItsConnection(found.Team, connection), capacity));
        }

        private TeamSettingDto SettingsOf(TeamOnItsConnection leafUnitOnItsConnection, LeafCapacityView capacity)
        {
            var leafUnit = leafUnitOnItsConnection.Team;
            var connection = leafUnitOnItsConnection.Connection;
            var leafUnitSettingDto = leafUnitOnItsConnection.ToTeamSettingDto(capacity, clock.Today, refinementSettings.Of(leafUnit.Id));
            leafUnitSettingDto.BlockedRuleSetJson = blockedItemService.GetEffectiveRuleSetJson(leafUnit, connection);
            leafUnitSettingDto.ForecastFilterRuleSetJson = forecastFilterRuleService.GetStoredRuleSetJsonForEditing(capacity.ForecastFilterRuleSetJson, connection);

            // A stage rule naming a field that went away would come back on the next save and fail its
            // validation, rejecting every later settings save; reading it without that field clears it.
            if (leafUnitSettingDto.Refinement is { } refinement
                && StageRuleHealing.HealedStageRulesOf(refinementSettings.Of(leafUnit.Id)?.StageRules, connection, forecastFilterRuleService) is { } stageRules)
            {
                refinement.StageRules = new StageRulesDto(stageRules);
            }

            return leafUnitSettingDto;
        }

        [NonAction]
        public ActionResult<WorkItemRuleSchema> GetForecastFilterSchema(int unitId)
        {
            return this.GetTeamOnItsConnectionAndExecuteAction(unitReader, connectionReader, unitId, leafUnit => forecastFilterRuleService.GetSchema(leafUnit.Connection));
        }
    }
#pragma warning restore S6960
}
